using System.Text.Json;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Assets;
using LoqaHR.Access.Models.Integration;
using LoqaHR.Dtos.AssetDtos;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.Workflow;
using LoqaHR.ERPIntegration.Interfaces;
using LoqaHR.Services.Integration;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Asset
{
    /// <summary>
    /// Fixed assets. D365 is the master of the asset and its financial data; LoqaHR can request edits of the
    /// non-financial fields (name, location, room, barcode, serial, make/model/year, responsible employee,
    /// classification = D365 major type, priority, expected delivery date). An edit goes through the workflow
    /// "AssetChangeRequests"; on final approval it is applied here (AssetWorkflow) and sent to D365 by the outbox job.
    /// </summary>
    public class AssetService : IAssetService
    {
        private readonly AppDbContext _context;
        private readonly IWorkflowEngineService _workflow;
        private readonly IApprovalService _approvals;
        private readonly IERPSrvs _erp;
        private readonly ILogger<AssetService> _log;

        public AssetService(AppDbContext context, IWorkflowEngineService workflow, IApprovalService approvals, IERPSrvs erp, ILogger<AssetService> log)
        {
            _context = context;
            _workflow = workflow;
            _approvals = approvals;
            _erp = erp;
            _log = log;
        }

        // ------------------------------------------------------------------ read

        public async Task<ResponseDTO> GetAll(AssetFilterDto filter, int currentUserId, bool canSeeAll)
        {
            filter ??= new AssetFilterDto();
            var q = _context.AssetModel.AsNoTracking().AsQueryable();

            string? email = filter.Email?.Trim();
            if (!canSeeAll)
            {
                // employees see their own assets only, whatever e-mail they pass
                email = await _context.Users.Where(u => u.Id == currentUserId).Select(u => u.Email).FirstOrDefaultAsync();
                if (string.IsNullOrEmpty(email)) return ResponseDTO.Error("Your account has no e-mail");
            }
            if (!string.IsNullOrEmpty(email))
            {
                var owner = await FindUserByEmail(email);
                if (owner == null) return ResponseDTO.Error($"No employee with the e-mail {email}");
                var code = owner.UniqueId;
                q = q.Where(a => (code != null && code != "" && a.WorkerCode == code) || a.UserId == owner.Id);
            }

            if (!string.IsNullOrWhiteSpace(filter.WorkerCode)) q = q.Where(a => a.WorkerCode == filter.WorkerCode);
            if (!string.IsNullOrWhiteSpace(filter.Classification)) q = q.Where(a => a.Classification == filter.Classification);
            if (filter.Priority.HasValue) q = q.Where(a => a.Priority == filter.Priority);

            var search = filter.SearchProperty?.Trim();
            if (!string.IsNullOrEmpty(search))
                q = q.Where(e =>
                    (e.AssetId != null && e.AssetId.Contains(search))
                    || (e.AssetName != null && e.AssetName.Contains(search))
                    || (e.BranchCode != null && e.BranchCode.Contains(search))
                    || (e.SerialNum != null && e.SerialNum.Contains(search))
                    || (e.Barcode != null && e.Barcode.Contains(search))
                    || (e.WorkerName != null && e.WorkerName.Contains(search)));

            q = ApplySorting(q, filter);
            int total = await q.CountAsync();
            int pageSize = filter.PageSize is > 0 and <= 1000 ? filter.PageSize : 100;
            int pageIndex = filter.PageIndex > 0 ? filter.PageIndex : 1;

            var rows = await q.Skip((pageIndex - 1) * pageSize).Take(pageSize).Select(ToDto()).ToListAsync();
            await FillPending(rows);
            return ResponseDTO.SuccessPaginatedRes(rows, total, pageIndex, pageSize);
        }

        public async Task<ResponseDTO> GetById(string assetId, int currentUserId, bool canSeeAll)
        {
            var asset = await _context.AssetModel.AsNoTracking().Where(x => x.AssetId == assetId).Select(ToDto()).FirstOrDefaultAsync();
            if (asset == null) return ResponseDTO.Error("Asset not found");
            if (!canSeeAll && !await IsOwner(asset, currentUserId)) return ResponseDTO.Error("Asset not found");
            await FillPending(new List<AssetDto> { asset });
            return ResponseDTO.Succeeded(_data: asset);
        }

        private async Task<bool> IsOwner(AssetDto asset, int userId)
        {
            if (asset.UserId == userId) return true;
            var code = await _context.Users.Where(u => u.Id == userId).Select(u => u.UniqueId).FirstOrDefaultAsync();
            return !string.IsNullOrEmpty(code) && asset.WorkerCode == code;
        }

        private async Task FillPending(List<AssetDto> rows)
        {
            if (rows.Count == 0) return;
            var ids = rows.Select(r => r.id).ToList();
            var pending = await _context.AssetChangeRequests.AsNoTracking()
                .Where(x => ids.Contains(x.AssetModelId) && x.Status == RequestStatus.Pending)
                .Select(x => new { x.AssetModelId, x.Id }).ToListAsync();
            foreach (var r in rows)
                r.PendingChangeRequestId = pending.FirstOrDefault(p => p.AssetModelId == r.id)?.Id;
        }

        private static System.Linq.Expressions.Expression<Func<AssetModel, AssetDto>> ToDto() => e => new AssetDto
        {
            id = e.Id,
            AssetId = e.AssetId,
            AssetName = e.AssetName,
            BranchCode = e.BranchCode,
            Location = e.Location,
            Barcode = e.Barcode,
            RoomNumber = e.RoomNumber,
            Department = e.Department,
            WorkerResponsible = e.WorkerResponsible,
            SerialNum = e.SerialNum,
            ModelYear = e.ModelYear,
            Model = e.Model,
            Make = e.Make,
            WorkerName = e.WorkerName,
            AssetType = e.AssetType,
            AssetGroup = e.AssetGroup,
            BranchSelfServicID = e.BranchSelfServicID,
            DepartmentCode = e.DepartmentCode,
            BusinessUnitCode = e.BusinessUnitCode,
            AcquisitionDate = e.AcquisitionDate,
            UserId = e.UserId ?? 0,
            WorkerCode = e.WorkerCode,
            Classification = e.Classification,
            ClassificationName = e.ClassificationName,
            Priority = e.Priority,
            ExpectedDeliveryDate = e.ExpectedDeliveryDate,
        };

        private static IQueryable<AssetModel> ApplySorting(IQueryable<AssetModel> query, BaseFilterDto serch)
        {
            if (string.IsNullOrEmpty(serch?.SortProperty))
                return query.OrderByDescending(m => m.Id);
            var asc = serch.IsAscending ?? true;
            return serch.SortProperty.Trim().ToLower() switch
            {
                "date" => asc ? query.OrderBy(m => m.AcquisitionDate) : query.OrderByDescending(m => m.AcquisitionDate),
                "assetid" => asc ? query.OrderBy(m => m.AssetId) : query.OrderByDescending(m => m.AssetId),
                "name" => asc ? query.OrderBy(m => m.AssetName) : query.OrderByDescending(m => m.AssetName),
                "location" => asc ? query.OrderBy(m => m.Location) : query.OrderByDescending(m => m.Location),
                "priority" => asc ? query.OrderBy(m => m.Priority) : query.OrderByDescending(m => m.Priority),
                "expecteddeliverydate" => asc ? query.OrderBy(m => m.ExpectedDeliveryDate) : query.OrderByDescending(m => m.ExpectedDeliveryDate),
                "classification" => asc ? query.OrderBy(m => m.Classification) : query.OrderByDescending(m => m.Classification),
                "id" => asc ? query.OrderBy(m => m.Id) : query.OrderByDescending(m => m.Id),
                _ => query.OrderByDescending(m => m.Id),
            };
        }

        private Task<LoqaHR.Access.Identity.AppUser?> FindUserByEmail(string email)
        {
            var normalized = email.Trim().ToUpperInvariant();
            return _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.NormalizedEmail == normalized);
        }

        // ------------------------------------------------------------------ from D365 (push of the old integration)

        public async Task<ResponseDTO> CreateFromERP(AssetDto vm, int currentUserId = 0)
        {
            if (vm == null || string.IsNullOrWhiteSpace(vm.AssetId)) return ResponseDTO.Error("AssetId is required");
            var rec = await _context.AssetModel.FirstOrDefaultAsync(x => x.AssetId == vm.AssetId);
            bool isNew = rec == null;
            rec ??= new AssetModel { AssetId = vm.AssetId };

            // D365 fields only: the LoqaHR fields (classification, priority, expected delivery, pending changes) are kept
            rec.AssetName = vm.AssetName;
            rec.BranchCode = vm.BranchCode ?? "";
            rec.Location = vm.Location ?? "";
            rec.Barcode = vm.Barcode ?? "";
            rec.RoomNumber = vm.RoomNumber ?? "";
            rec.Department = vm.Department;
            rec.WorkerResponsible = vm.WorkerResponsible;
            rec.SerialNum = vm.SerialNum ?? "";
            rec.ModelYear = vm.ModelYear ?? "";
            rec.Model = vm.Model ?? "";
            rec.Make = vm.Make ?? "";
            rec.WorkerName = vm.WorkerName ?? "";
            rec.AssetType = vm.AssetType ?? "";
            rec.AssetGroup = vm.AssetGroup ?? "";
            rec.DepartmentCode = vm.DepartmentCode ?? "";
            rec.BusinessUnitCode = vm.BusinessUnitCode ?? "";
            rec.AcquisitionDate = vm.AcquisitionDate;
            rec.UserId = vm.UserId == 0 ? null : vm.UserId;
            if (rec.UserId is int uid)
            {
                var code = await _context.Users.Where(u => u.Id == uid).Select(u => u.UniqueId).FirstOrDefaultAsync();
                if (!string.IsNullOrEmpty(code)) rec.WorkerCode = code;
            }
            else if (!isNew && vm.UserId == 0)
            {
                rec.WorkerCode = null;
            }
            // the push carries these only when the sender knows them (new D365 code / API callers)
            if (vm.Classification != null) rec.Classification = vm.Classification;
            if (vm.ClassificationName != null) rec.ClassificationName = vm.ClassificationName;
            if (vm.Priority.HasValue) rec.Priority = vm.Priority.Value;
            if (vm.ExpectedDeliveryDate.HasValue) rec.ExpectedDeliveryDate = vm.ExpectedDeliveryDate;

            try
            {
                if (isNew) _context.Add(rec);
                await _context.SaveChangesAsync();
                int? workflowRequestId = null;
                string? workflowError = null;
                if (isNew) (workflowRequestId, workflowError) = await StartNewAssetWorkflowAsync(rec, currentUserId);
                return ResponseDTO.Succeeded(_data: new { rec.Id, rec.AssetId, workflowRequestId, workflowError });
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Asset {AssetId} from ERP", vm.AssetId);
                return ResponseDTO.Error($"Exception - {ex.Message}");
            }
        }

        // ------------------------------------------------------------------ edit request (workflow)

        public async Task<ResponseDTO> RequestUpdate(AssetUpdateRequestDto dto, int currentUserId)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.AssetId)) return ResponseDTO.Error("AssetId is required");
            var asset = await _context.AssetModel.FirstOrDefaultAsync(x => x.AssetId == dto.AssetId);
            if (asset == null) return ResponseDTO.Error("Asset not found");
            if (await _context.AssetChangeRequests.AnyAsync(x => x.AssetModelId == asset.Id && x.Status == RequestStatus.Pending))
                return ResponseDTO.Error("This asset already has a change waiting for approval");

            var errors = new List<string>();
            string name = (dto.AssetName ?? "").Trim();
            if (name.Length == 0) errors.Add("Asset name is required");
            Check(errors, name, 120, "Asset name");
            Check(errors, dto.Location, 120, "Location");
            Check(errors, dto.RoomNumber, 120, "Room number");
            Check(errors, dto.Barcode, 500, "Barcode");
            Check(errors, dto.SerialNum, 120, "Serial number");
            Check(errors, dto.Make, 120, "Make");
            Check(errors, dto.Model, 120, "Model");
            Check(errors, dto.ModelYear, 20, "Model year");
            Check(errors, dto.Classification, 20, "Classification");
            Check(errors, dto.Reason, 500, "Reason");
            if (!Enum.IsDefined(typeof(AssetPriority), dto.Priority)) errors.Add("Priority is not valid");
            var workerCode = string.IsNullOrWhiteSpace(dto.WorkerCode) ? null : dto.WorkerCode.Trim();
            if (workerCode != null && !await _context.Users.AnyAsync(u => u.UniqueId == workerCode))
                errors.Add($"No employee with the code {workerCode}");
            if (errors.Count > 0) return ResponseDTO.ErrorData(string.Join(Environment.NewLine, errors), errors);

            var request = new AssetChangeRequestModel
            {
                AssetModelId = asset.Id,
                AssetId = asset.AssetId,                 // never changed
                AssetName = name,
                Location = T(dto.Location),
                RoomNumber = T(dto.RoomNumber),
                Barcode = T(dto.Barcode),
                SerialNum = T(dto.SerialNum),
                Make = T(dto.Make),
                Model = T(dto.Model),
                ModelYear = T(dto.ModelYear),
                WorkerCode = workerCode,
                Classification = string.IsNullOrWhiteSpace(dto.Classification) ? null : dto.Classification.Trim(),
                Priority = dto.Priority,
                ExpectedDeliveryDate = dto.ExpectedDeliveryDate?.Date,
                Reason = string.IsNullOrWhiteSpace(dto.Reason) ? null : dto.Reason.Trim(),
                OldValuesJson = JsonSerializer.Serialize(Snapshot(asset)),
                UserId = currentUserId,
                Status = RequestStatus.Pending,
            };
            if (!Diff(request).Any()) return ResponseDTO.Error("Nothing was changed");

            _context.AssetChangeRequests.Add(request);
            await _context.SaveChangesAsync();

            var started = await _workflow.StartWorkflowAsync(ErpOutboxQueue.AssetChangeRequests, request.Id, currentUserId, null);
            if (!started.IsSuccess)
            {
                _context.AssetChangeRequests.Remove(request);
                await _context.SaveChangesAsync();
                return ResponseDTO.Error(string.IsNullOrEmpty(started.Message) ? "The approval could not start" : started.Message);
            }
            return ResponseDTO.Succeeded("Sent for approval", request.Id);
        }

        /// <summary>
        /// A new asset goes straight into the asset workflow ("AssetChangeRequests"): a request holding the asset's values
        /// (shown as "→ value" to the approvers), requested by the responsible employee, else by the caller.
        /// The asset is kept even when the workflow can't start (no workflow defined): the reason is returned and logged.
        /// </summary>
        private async Task<(int? RequestId, string? Error)> StartNewAssetWorkflowAsync(AssetModel asset, int callerUserId)
        {
            try
            {
                if (await _context.AssetChangeRequests.AnyAsync(x => x.AssetModelId == asset.Id && x.Status == RequestStatus.Pending))
                    return (null, null);
                var requester = asset.UserId is int u && u > 0 ? u : callerUserId;
                if (requester <= 0) return (null, "No requester for the asset workflow");

                var request = new AssetChangeRequestModel
                {
                    AssetModelId = asset.Id,
                    AssetId = asset.AssetId,
                    AssetName = asset.AssetName ?? "",
                    Location = T(asset.Location),
                    RoomNumber = T(asset.RoomNumber),
                    Barcode = T(asset.Barcode),
                    SerialNum = T(asset.SerialNum),
                    Make = T(asset.Make),
                    Model = T(asset.Model),
                    ModelYear = T(asset.ModelYear),
                    WorkerCode = asset.WorkerCode,
                    Classification = asset.Classification,
                    Priority = asset.Priority,
                    ExpectedDeliveryDate = asset.ExpectedDeliveryDate?.Date,
                    Reason = "New asset",
                    IsNewAsset = true,
                    OldValuesJson = JsonSerializer.Serialize(new AssetSnapshot()),   // nothing before: every value shows as new
                    UserId = requester,
                    Status = RequestStatus.Pending,
                };
                _context.AssetChangeRequests.Add(request);
                await _context.SaveChangesAsync();

                var started = await _workflow.StartWorkflowAsync(ErpOutboxQueue.AssetChangeRequests, request.Id, requester, null);
                if (started.IsSuccess) return (request.Id, null);

                _context.AssetChangeRequests.Remove(request);
                await _context.SaveChangesAsync();
                var why = string.IsNullOrEmpty(started.Message) ? "The approval could not start" : started.Message;
                _log.LogWarning("New asset {AssetId}: workflow not started: {Reason}", asset.AssetId, why);
                return (null, why);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "New asset {AssetId}: workflow", asset.AssetId);
                return (null, ex.Message);
            }
        }

        public async Task<ResponseDTO> CancelRequest(int requestId, int currentUserId, bool isAdmin)
        {
            var r = await _context.AssetChangeRequests.FirstOrDefaultAsync(x => x.Id == requestId);
            if (r == null || (!isAdmin && r.UserId != currentUserId)) return ResponseDTO.Error("Request not found");
            if (r.Status != RequestStatus.Pending) return ResponseDTO.Error("Only a pending request can be cancelled");
            var res = await _workflow.CancelWorkflowAsync(ErpOutboxQueue.AssetChangeRequests, requestId, currentUserId, "Cancelled by the requester");
            if (!res.IsSuccess) r.Status = RequestStatus.Cancelled;
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Cancelled");
        }

        public async Task<ResponseDTO> ChangeRequests(string? assetId, RequestStatus? status)
        {
            var q = _context.AssetChangeRequests.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(assetId)) q = q.Where(x => x.AssetId == assetId);
            if (status.HasValue) q = q.Where(x => x.Status == status);
            var rows = await q.OrderByDescending(x => x.Id).Take(500).ToListAsync();
            return ResponseDTO.Succeeded(_data: await ToDtos(rows));
        }

        public async Task<ResponseDTO> PendingByApproverEmail(string? approverEmail, int currentUserId, bool canQueryOthers, int pageIndex, int pageSize)
        {
            LoqaHR.Access.Identity.AppUser? approver;
            if (string.IsNullOrWhiteSpace(approverEmail))
            {
                approver = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == currentUserId);
            }
            else
            {
                approver = await FindUserByEmail(approverEmail);
                if (approver == null) return ResponseDTO.Error($"No user with the e-mail {approverEmail}");
            }
            if (approver == null) return ResponseDTO.Error("User not found");
            if (!canQueryOthers && approver.Id != currentUserId)
                return ResponseDTO.Error("You can only see the approvals waiting for you");

            var res = await _approvals.PendingForApprove(WorkflowState.PendingApproval,
                new ApprovalFilter
                {
                    TargetEntity = ErpOutboxQueue.AssetChangeRequests,
                    PageIndex = pageIndex > 0 ? pageIndex : 1,
                    PageSize = pageSize is > 0 and <= 200 ? pageSize : 25,
                },
                approver.Id, isAdmin: false);
            if (!res.IsSuccess || res.Data is not IEnumerable<WorkflowStepInstanceDto> steps) return res;

            var stepList = steps.ToList();
            var ids = stepList.Select(s => s.WorkflowInstance?.TargetEntityId ?? 0).Where(i => i > 0).Distinct().ToList();
            var requests = await _context.AssetChangeRequests.AsNoTracking().Where(x => ids.Contains(x.Id)).ToListAsync();
            var dtos = (await ToDtos(requests)).ToDictionary(d => d.Id);

            var list = stepList.Select(s => new AssetPendingApprovalDto
            {
                StepId = s.Id,
                WorkflowInstanceId = s.WorkflowInstanceId,
                StepOrder = s.StepOrder,
                DueAt = s.DueAt,
                IsOverdue = s.IsOverdue,
                IsDelegated = s.IsDelegated,
                RequesterName = s.RequesterUserName,
                Request = dtos.TryGetValue(s.WorkflowInstance?.TargetEntityId ?? 0, out var d) ? d : null,
            }).ToList();
            return new ResponseDTO { IsSuccess = true, Message = res.Message, Data = list, DataPages = res.DataPages };
        }

        private async Task<List<AssetChangeRequestDto>> ToDtos(List<AssetChangeRequestModel> rows)
        {
            if (rows.Count == 0) return new List<AssetChangeRequestDto>();
            var userIds = rows.Select(r => r.UserId).Distinct().ToList();
            var names = await _context.Users.IgnoreQueryFilters().AsNoTracking().Where(u => userIds.Contains(u.Id))
                .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName }).ToDictionaryAsync(u => u.Id, u => u.Name.Trim());
            var reqIds = rows.Select(r => r.Id).ToList();
            var outbox = await _context.ErpOutbox.AsNoTracking()
                .Where(o => o.TargetEntity == ErpOutboxQueue.AssetChangeRequests && reqIds.Contains(o.EntityId))
                .Select(o => new { o.EntityId, o.Status, o.LastError }).ToListAsync();

            return rows.Select(r =>
            {
                var o = outbox.FirstOrDefault(x => x.EntityId == r.Id);
                return new AssetChangeRequestDto
                {
                    Id = r.Id,
                    AssetModelId = r.AssetModelId,
                    AssetId = r.AssetId,
                    AssetName = r.AssetName,
                    Status = r.Status,
                    Reason = r.Reason,
                    IsNewAsset = r.IsNewAsset,
                    UserId = r.UserId,
                    RequesterName = names.TryGetValue(r.UserId, out var n) ? n : null,
                    CreatedAt = r.CreatedAt,
                    ApprovedOn = r.ApprovedOn,
                    AppliedAt = r.AppliedAt,
                    ErpStatus = o?.Status.ToString(),
                    ErpError = o?.Status == ErpOutboxStatus.Sent ? null : o?.LastError,
                    Changes = Diff(r).ToList(),
                    Values = new AssetUpdateRequestDto
                    {
                        AssetId = r.AssetId,
                        AssetName = r.AssetName,
                        Location = r.Location,
                        RoomNumber = r.RoomNumber,
                        Barcode = r.Barcode,
                        SerialNum = r.SerialNum,
                        Make = r.Make,
                        Model = r.Model,
                        ModelYear = r.ModelYear,
                        WorkerCode = r.WorkerCode,
                        Classification = r.Classification,
                        Priority = r.Priority,
                        ExpectedDeliveryDate = r.ExpectedDeliveryDate,
                        Reason = r.Reason,
                    },
                };
            }).ToList();
        }

        // ------------------------------------------------------------------ helpers shared with AssetWorkflow

        private static string T(string? s) => (s ?? "").Trim();

        private static void Check(List<string> errors, string? value, int max, string label)
        {
            if (value != null && value.Trim().Length > max) errors.Add($"{label} can't be longer than {max} characters");
        }

        private sealed class AssetSnapshot
        {
            public string? AssetName { get; set; }
            public string? Location { get; set; }
            public string? RoomNumber { get; set; }
            public string? Barcode { get; set; }
            public string? SerialNum { get; set; }
            public string? Make { get; set; }
            public string? Model { get; set; }
            public string? ModelYear { get; set; }
            public string? WorkerCode { get; set; }
            public string? Classification { get; set; }
            public AssetPriority Priority { get; set; }
            public DateTime? ExpectedDeliveryDate { get; set; }
        }

        private static AssetSnapshot Snapshot(AssetModel a) => new()
        {
            AssetName = a.AssetName,
            Location = a.Location,
            RoomNumber = a.RoomNumber,
            Barcode = a.Barcode,
            SerialNum = a.SerialNum,
            Make = a.Make,
            Model = a.Model,
            ModelYear = a.ModelYear,
            WorkerCode = a.WorkerCode,
            Classification = a.Classification,
            Priority = a.Priority,
            ExpectedDeliveryDate = a.ExpectedDeliveryDate?.Date,
        };

        /// <summary>The fields that differ between the asset (when requested) and the request.</summary>
        public static IEnumerable<AssetChangeFieldDto> Diff(AssetChangeRequestModel r)
        {
            AssetSnapshot old;
            try { old = JsonSerializer.Deserialize<AssetSnapshot>(r.OldValuesJson ?? "{}") ?? new AssetSnapshot(); }
            catch (JsonException) { old = new AssetSnapshot(); }

            static string? N(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
            static string? Dt(DateTime? d) => d?.ToString("yyyy-MM-dd");
            var pairs = new (string Field, string? From, string? To)[]
            {
                ("Name", N(old.AssetName), N(r.AssetName)),
                ("Location", N(old.Location), N(r.Location)),
                ("Room", N(old.RoomNumber), N(r.RoomNumber)),
                ("Barcode", N(old.Barcode), N(r.Barcode)),
                ("Serial", N(old.SerialNum), N(r.SerialNum)),
                ("Make", N(old.Make), N(r.Make)),
                ("Model", N(old.Model), N(r.Model)),
                ("ModelYear", N(old.ModelYear), N(r.ModelYear)),
                ("ResponsibleEmployee", N(old.WorkerCode), N(r.WorkerCode)),
                ("Classification", N(old.Classification), N(r.Classification)),
                ("Priority", old.Priority.ToString(), r.Priority.ToString()),
                ("ExpectedDeliveryDate", Dt(old.ExpectedDeliveryDate), Dt(r.ExpectedDeliveryDate)),
            };
            return pairs.Where(p => !string.Equals(p.From, p.To, StringComparison.Ordinal))
                .Select(p => new AssetChangeFieldDto { Field = p.Field, From = p.From, To = p.To });
        }

        /// <summary>Copies the approved values to the asset (the asset number and financial fields are never touched).</summary>
        public static void Apply(AssetChangeRequestModel r, AssetModel a)
        {
            a.AssetName = r.AssetName;
            a.Location = r.Location;
            a.RoomNumber = r.RoomNumber;
            a.Barcode = r.Barcode;
            a.SerialNum = r.SerialNum;
            a.Make = r.Make;
            a.Model = r.Model;
            a.ModelYear = r.ModelYear;
            a.WorkerCode = r.WorkerCode;
            if (r.Classification != a.Classification) a.ClassificationName = null; // refreshed by the D365 sync
            a.Classification = r.Classification;
            a.Priority = r.Priority;
            a.ExpectedDeliveryDate = r.ExpectedDeliveryDate;
        }

        // ------------------------------------------------------------------ D365 reads

        public async Task<ResponseDTO> Classifications()
        {
            var res = await _erp.GetAssetMajorTypes();
            if (res.IsSuccess && res.Data is JsonElement data && data.ValueKind == JsonValueKind.Array)
            {
                var list = data.EnumerateArray()
                    .Select(e => new AssetClassificationDto { Code = Str(e, "Code"), Name = Str(e, "Name") })
                    .Where(c => c.Code != "")
                    .ToList();
                if (list.Count > 0) return ResponseDTO.Succeeded(_data: list);
            }
            // D365 not reachable: the classifications already used on the assets
            var local = await _context.AssetModel.AsNoTracking()
                .Where(a => a.Classification != null && a.Classification != "")
                .GroupBy(a => a.Classification!)
                .Select(g => new AssetClassificationDto { Code = g.Key, Name = g.Max(x => x.ClassificationName) ?? g.Key })
                .OrderBy(c => c.Code).ToListAsync();
            return ResponseDTO.Succeeded(res.IsSuccess ? "success" : "D365 is not reachable: the list comes from the assets", local);
        }

        public async Task<ResponseDTO> SyncFromErp(int currentUserId = 0)
        {
            const int pageSize = 500;
            string after = "";
            int read = 0, updated = 0, added = 0, sentForApproval = 0;
            // the first import (no assets yet) loads the register without approvals; afterwards new assets go to the workflow
            var firstImport = !await _context.AssetModel.AnyAsync();
            var newAssets = new List<AssetModel>();
            var users = await _context.Users.AsNoTracking()
                .Where(u => u.UniqueId != null && u.UniqueId != "")
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName })
                .ToListAsync();
            var byCode = users.GroupBy(u => u.UniqueId!).ToDictionary(g => g.Key, g => g.First());

            for (int page = 0; page < 1000; page++)
            {
                var res = await _erp.GetAssetsInfo(after, pageSize);
                if (!res.IsSuccess) return ResponseDTO.Error($"D365: {res.Describe()}");
                if (res.Data is not JsonElement data || data.ValueKind != JsonValueKind.Array) break;
                var items = data.EnumerateArray().ToList();
                if (items.Count == 0) break;

                var codes = items.Select(i => Str(i, "AssetId")).Where(c => c != "").ToList();
                var assets = await _context.AssetModel.Where(a => codes.Contains(a.AssetId)).ToDictionaryAsync(a => a.AssetId);
                foreach (var i in items)
                {
                    var id = Str(i, "AssetId");
                    if (id == "") continue;
                    read++;
                    if (!assets.TryGetValue(id, out var a))
                    {
                        a = new AssetModel
                        {
                            AssetId = id,
                            AssetName = Str(i, "Name"),
                            Location = Str(i, "Location"),
                            RoomNumber = Str(i, "RoomNumber"),
                            Barcode = Str(i, "Barcode"),
                            SerialNum = Str(i, "SerialNum"),
                            Make = Str(i, "Make"),
                            Model = Str(i, "Model"),
                            ModelYear = Str(i, "ModelYear"),
                            AssetGroup = Str(i, "AssetGroup"),
                            AssetType = Str(i, "AssetType"),
                            AcquisitionDate = Date(i, "AcquisitionDate") ?? DateTime.Today,
                            UserId = null,
                        };
                        _context.AssetModel.Add(a);
                        newAssets.Add(a);
                        added++;
                    }
                    else updated++;

                    a.Classification = Null(Str(i, "MajorType"));
                    a.ClassificationName = Null(Str(i, "MajorTypeName"));
                    var p = Int(i, "Priority");
                    if (Enum.IsDefined(typeof(AssetPriority), p)) a.Priority = (AssetPriority)p;
                    a.ExpectedDeliveryDate = Date(i, "ExpectedDeliveryDate");
                    var code = Null(Str(i, "ResponsibleWorkerCode"));
                    a.WorkerCode = code;
                    if (code != null && byCode.TryGetValue(code, out var u))
                    {
                        a.UserId = u.Id;
                        a.WorkerName = u.Name.Trim();
                    }
                }
                await _context.SaveChangesAsync();
                after = codes.Max(StringComparer.Ordinal) ?? after;
                if (items.Count < pageSize) break;
            }
            if (!firstImport)
                foreach (var a in newAssets)
                    if ((await StartNewAssetWorkflowAsync(a, currentUserId)).RequestId != null) sentForApproval++;
            return ResponseDTO.Succeeded($"{read} assets read, {updated} updated, {added} added, {sentForApproval} sent for approval",
                new { read, updated, added, sentForApproval });
        }

        private static string Str(JsonElement e, string name)
        {
            foreach (var p in e.EnumerateObject())
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase) || string.Equals(p.Name, "Param" + name, StringComparison.OrdinalIgnoreCase))
                    return p.Value.ValueKind == JsonValueKind.String ? (p.Value.GetString() ?? "").Trim() : p.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined ? "" : p.Value.ToString();
            return "";
        }

        private static int Int(JsonElement e, string name) => int.TryParse(Str(e, name), out var v) ? v : 0;

        /// <summary>D365 dates; the empty D365 date (1900-01-01) is null.</summary>
        private static DateTime? Date(JsonElement e, string name)
        {
            var s = Str(e, name);
            if (!DateTime.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d)) return null;
            return d.Year <= 1900 ? null : d.Date;
        }

        private static string? Null(string s) => string.IsNullOrWhiteSpace(s) ? null : s;
    }
}
