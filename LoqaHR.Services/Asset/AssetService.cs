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
    /// Fixed assets. D365 is the master of the asset and its financial data. LoqaHR corrects the non-financial
    /// values (name, branch, location, room, barcode, serial, make/model/year, responsible employee,
    /// classification = D365 major type, priority, expected delivery date) directly on the asset: no approval,
    /// no change table. An edit sets AssetModel.NeedsErpUpdate and queues the asset in the ERP outbox, which sends
    /// the values to D365 and clears the flag. The approval workflow "Assets" runs for a new asset, and again
    /// whenever the asset's branch changes.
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
            if (filter.NeedsErpUpdate.HasValue) q = q.Where(a => a.NeedsErpUpdate == filter.NeedsErpUpdate);
            if (filter.WorkflowStatus.HasValue) q = q.Where(a => a.WorkflowStatus == filter.WorkflowStatus);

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
            await FillExtras(rows);
            return ResponseDTO.SuccessPaginatedRes(rows, total, pageIndex, pageSize);
        }

        public async Task<ResponseDTO> GetById(string assetId, int currentUserId, bool canSeeAll)
        {
            var asset = await _context.AssetModel.AsNoTracking().Where(x => x.AssetId == assetId).Select(ToDto()).FirstOrDefaultAsync();
            if (asset == null) return ResponseDTO.Error("Asset not found");
            if (!canSeeAll && !await IsOwner(asset, currentUserId)) return ResponseDTO.Error("Asset not found");
            await FillExtras(new List<AssetDto> { asset });
            return ResponseDTO.Succeeded(_data: asset);
        }

        private async Task<bool> IsOwner(AssetDto asset, int userId)
        {
            if (asset.UserId == userId) return true;
            var code = await _context.Users.Where(u => u.Id == userId).Select(u => u.UniqueId).FirstOrDefaultAsync();
            return !string.IsNullOrEmpty(code) && asset.WorkerCode == code;
        }

        /// <summary>D365 send status of the last edit and the name of who edited.</summary>
        private async Task FillExtras(List<AssetDto> rows)
        {
            if (rows.Count == 0) return;
            var ids = rows.Select(r => r.id).ToList();
            var outbox = await _context.ErpOutbox.AsNoTracking()
                .Where(o => o.TargetEntity == ErpOutboxQueue.Assets && ids.Contains(o.EntityId))
                .Select(o => new { o.EntityId, o.Status, o.LastError }).ToListAsync();
            var editorIds = await _context.AssetModel.AsNoTracking()
                .Where(a => ids.Contains(a.Id) && a.ValuesUpdatedBy != null)
                .Select(a => new { a.Id, a.ValuesUpdatedBy }).ToListAsync();
            var userIds = editorIds.Select(e => e.ValuesUpdatedBy!.Value).Distinct().ToList();
            var names = await _context.Users.IgnoreQueryFilters().AsNoTracking().Where(u => userIds.Contains(u.Id))
                .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName }).ToDictionaryAsync(u => u.Id, u => u.Name.Trim());
            foreach (var r in rows)
            {
                var o = outbox.FirstOrDefault(x => x.EntityId == r.id);
                r.ErpStatus = o?.Status.ToString();
                r.ErpError = o == null || o.Status == ErpOutboxStatus.Sent ? null : o.LastError;
                var by = editorIds.FirstOrDefault(e => e.Id == r.id)?.ValuesUpdatedBy;
                r.ValuesUpdatedByName = by is int b && names.TryGetValue(b, out var n) ? n : null;
            }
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
            NeedsErpUpdate = e.NeedsErpUpdate,
            ValuesUpdatedAt = e.ValuesUpdatedAt,
            ErpUpdatedAt = e.ErpUpdatedAt,
            WorkflowStatus = e.WorkflowStatus,
            WorkflowReason = e.WorkflowReason,
            PreviousBranchCode = e.PreviousBranchCode,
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
            // values corrected in LoqaHR and not in D365 yet are kept (the push still carries the old D365 values)
            bool keepLocal = !isNew && rec.NeedsErpUpdate;
            string oldBranch = rec.BranchCode ?? "";

            // D365 fields only: the LoqaHR fields (classification, priority, expected delivery) are kept
            if (!keepLocal)
            {
                rec.AssetName = vm.AssetName;
                rec.BranchCode = vm.BranchCode ?? "";
                rec.Location = vm.Location ?? "";
                rec.Barcode = vm.Barcode ?? "";
                rec.RoomNumber = vm.RoomNumber ?? "";
                rec.SerialNum = vm.SerialNum ?? "";
                rec.ModelYear = vm.ModelYear ?? "";
                rec.Model = vm.Model ?? "";
                rec.Make = vm.Make ?? "";
            }
            rec.Department = vm.Department;
            rec.WorkerResponsible = vm.WorkerResponsible;
            rec.AssetType = vm.AssetType ?? "";
            rec.AssetGroup = vm.AssetGroup ?? "";
            rec.DepartmentCode = vm.DepartmentCode ?? "";
            rec.BusinessUnitCode = vm.BusinessUnitCode ?? "";
            rec.AcquisitionDate = vm.AcquisitionDate;
            if (!keepLocal)
            {
                rec.WorkerName = vm.WorkerName ?? "";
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
            }

            try
            {
                if (isNew) _context.Add(rec);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Asset {AssetId} from ERP", vm.AssetId);
                return ResponseDTO.Error($"Exception - {ex.Message}");
            }

            // approval: a new asset, or an asset that moved to another branch
            string? workflowError = null;
            bool workflowStarted = false;
            if (isNew)
                (workflowStarted, workflowError) = await StartAssetWorkflowAsync(rec, AssetWorkflowReason.NewAsset, null, currentUserId, callerIsRequester: false);
            else if (BranchChanged(oldBranch, rec.BranchCode))
                (workflowStarted, workflowError) = await StartAssetWorkflowAsync(rec, AssetWorkflowReason.BranchChanged, oldBranch, currentUserId, callerIsRequester: false);

            return ResponseDTO.Succeeded(_data: new { rec.Id, rec.AssetId, workflowStarted, workflowError });
        }

        private static bool BranchChanged(string? oldBranch, string? newBranch) =>
            !string.IsNullOrWhiteSpace(oldBranch) && !string.IsNullOrWhiteSpace(newBranch)
            && !string.Equals(oldBranch.Trim(), newBranch.Trim(), StringComparison.OrdinalIgnoreCase);

        // ------------------------------------------------------------------ approval workflow "Assets"

        /// <summary>
        /// Puts the asset in the approval workflow (new asset / branch change). A workflow still running for the asset
        /// is cancelled first, so the approval always starts again from the first step.
        /// The requester is the caller for an edit in LoqaHR, else the asset's employee (falls back to the caller).
        /// </summary>
        private async Task<(bool Started, string? Error)> StartAssetWorkflowAsync(AssetModel asset, AssetWorkflowReason reason, string? previousBranch, int callerUserId, bool callerIsRequester)
        {
            try
            {
                int requester = callerIsRequester && callerUserId > 0 ? callerUserId
                    : asset.UserId is int u && u > 0 ? u : callerUserId;
                if (requester <= 0) return (false, "No requester for the asset approval (the asset has no employee)");

                if (asset.WorkflowStatus == RequestStatus.Pending)
                {
                    var cancelled = await _workflow.CancelWorkflowAsync(ErpOutboxQueue.Assets, asset.Id, requester,
                        reason == AssetWorkflowReason.BranchChanged ? "The asset's branch changed: the approval starts again" : "Started again");
                    if (!cancelled.IsSuccess) _log.LogWarning("Asset {AssetId}: previous approval not cancelled: {Reason}", asset.AssetId, cancelled.Message);
                }

                var before = (asset.WorkflowStatus, asset.WorkflowReason, asset.PreviousBranchCode, asset.WorkflowRequesterId, asset.WorkflowStartedAt, asset.ApprovedBy, asset.ApprovedOn);
                asset.WorkflowStatus = RequestStatus.Pending;
                asset.WorkflowReason = reason;
                asset.PreviousBranchCode = reason == AssetWorkflowReason.BranchChanged ? previousBranch : null;
                asset.WorkflowRequesterId = requester;
                asset.WorkflowStartedAt = DateTime.UtcNow;
                asset.ApprovedBy = null;
                asset.ApprovedOn = null;
                await _context.SaveChangesAsync();

                var started = await _workflow.StartWorkflowAsync(ErpOutboxQueue.Assets, asset.Id, requester, null);
                if (started.IsSuccess) return (true, null);

                // keep what was there before (e.g. the earlier approval of the asset)
                (asset.WorkflowStatus, asset.WorkflowReason, asset.PreviousBranchCode, asset.WorkflowRequesterId, asset.WorkflowStartedAt, asset.ApprovedBy, asset.ApprovedOn) = before;
                if (before.WorkflowStatus == RequestStatus.Pending) asset.WorkflowStatus = RequestStatus.Cancelled;
                await _context.SaveChangesAsync();
                var why = string.IsNullOrEmpty(started.Message) ? "The approval could not start" : started.Message;
                _log.LogWarning("Asset {AssetId}: workflow ({Reason}) not started: {Why}", asset.AssetId, reason, why);
                return (false, why);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Asset {AssetId}: workflow", asset.AssetId);
                return (false, ex.Message);
            }
        }

        // ------------------------------------------------------------------ edit (direct correction)

        public async Task<ResponseDTO> UpdateAsset(AssetUpdateRequestDto dto, int currentUserId)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.AssetId)) return ResponseDTO.Error("AssetId is required");
            var asset = await _context.AssetModel.FirstOrDefaultAsync(x => x.AssetId == dto.AssetId);
            if (asset == null) return ResponseDTO.Error("Asset not found");

            var errors = new List<string>();
            string name = (dto.AssetName ?? "").Trim();
            if (name.Length == 0) errors.Add("Asset name is required");
            Check(errors, name, 120, "Asset name");
            Check(errors, dto.BranchCode, 120, "Branch");
            Check(errors, dto.Location, 120, "Location");
            Check(errors, dto.RoomNumber, 120, "Room number");
            Check(errors, dto.Barcode, 500, "Barcode");
            Check(errors, dto.SerialNum, 120, "Serial number");
            Check(errors, dto.Make, 120, "Make");
            Check(errors, dto.Model, 120, "Model");
            Check(errors, dto.ModelYear, 20, "Model year");
            Check(errors, dto.Classification, 20, "Classification");
            if (!Enum.IsDefined(typeof(AssetPriority), dto.Priority)) errors.Add("Priority is not valid");
            var workerCode = string.IsNullOrWhiteSpace(dto.WorkerCode) ? null : dto.WorkerCode.Trim();
            (int Id, string Name)? worker = null;
            if (workerCode != null)
            {
                var w = await _context.Users.AsNoTracking().Where(u => u.UniqueId == workerCode)
                    .Select(u => new { u.Id, Name = (u.FirstName + " " + u.LastName).Trim() }).FirstOrDefaultAsync();
                if (w == null) errors.Add($"No employee with the code {workerCode}");
                else worker = (w.Id, w.Name);
            }
            string? branch = dto.BranchCode == null ? null : dto.BranchCode.Trim();
            if (branch != null && !string.Equals(branch, asset.BranchCode ?? "", StringComparison.OrdinalIgnoreCase))
            {
                if (branch.Length == 0) errors.Add("Branch is required");
                else if (!(await BranchCodes()).Contains(branch, StringComparer.OrdinalIgnoreCase))
                    errors.Add($"Branch {branch} is not known (set the D365 code of the branch in the branches screen)");
            }
            if (errors.Count > 0) return ResponseDTO.ErrorData(string.Join(Environment.NewLine, errors), errors);

            var classification = string.IsNullOrWhiteSpace(dto.Classification) ? null : dto.Classification.Trim();
            var changed = new List<string>();
            void Set<TV>(string field, TV current, TV value, Action<TV> apply)
            {
                if (EqualityComparer<TV>.Default.Equals(current, value)) return;
                apply(value);
                changed.Add(field);
            }
            static string? N(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
            Set("Name", N(asset.AssetName), N(name), v => asset.AssetName = v ?? "");
            Set("Location", N(asset.Location), N(dto.Location), v => asset.Location = v ?? "");
            Set("Room", N(asset.RoomNumber), N(dto.RoomNumber), v => asset.RoomNumber = v ?? "");
            Set("Barcode", N(asset.Barcode), N(dto.Barcode), v => asset.Barcode = v ?? "");
            Set("Serial", N(asset.SerialNum), N(dto.SerialNum), v => asset.SerialNum = v ?? "");
            Set("Make", N(asset.Make), N(dto.Make), v => asset.Make = v ?? "");
            Set("Model", N(asset.Model), N(dto.Model), v => asset.Model = v ?? "");
            Set("ModelYear", N(asset.ModelYear), N(dto.ModelYear), v => asset.ModelYear = v ?? "");
            Set("ResponsibleEmployee", N(asset.WorkerCode), workerCode, v =>
            {
                asset.WorkerCode = v;
                if (worker is { } wk) { asset.UserId = wk.Id; asset.WorkerName = wk.Name; }
                else { asset.UserId = null; asset.WorkerName = ""; }
            });
            Set("Classification", N(asset.Classification), classification, v => { asset.Classification = v; asset.ClassificationName = null; }); // name: next D365 sync
            Set("Priority", asset.Priority, dto.Priority, v => asset.Priority = v);
            Set("ExpectedDeliveryDate", asset.ExpectedDeliveryDate?.Date, dto.ExpectedDeliveryDate?.Date, v => asset.ExpectedDeliveryDate = v);

            string oldBranch = asset.BranchCode ?? "";
            bool branchChanged = branch != null && branch.Length > 0 && !string.Equals(branch, oldBranch, StringComparison.OrdinalIgnoreCase);
            if (branchChanged) asset.BranchCode = branch!;

            if (changed.Count == 0 && !branchChanged) return ResponseDTO.Error("Nothing was changed");

            if (changed.Count > 0)
            {
                // the values D365 has to take: flag + outbox (each edit gets a new, higher D365 RequestID)
                asset.NeedsErpUpdate = true;
                asset.ValuesUpdatedAt = DateTime.UtcNow;
                asset.ValuesUpdatedBy = currentUserId > 0 ? currentUserId : null;
                asset.LastChangeRequestId = await NextErpRequestIdAsync();
                await ErpOutboxQueue.EnqueueAsync(_context, ErpOutboxQueue.Assets, asset.Id, asset.TenantId, resendIfSent: true);
            }
            await _context.SaveChangesAsync();

            string message = changed.Count > 0 ? "Saved. The changes are sent to D365" : "Saved";
            string? workflowError = null;
            if (branchChanged)
            {
                var (started, error) = await StartAssetWorkflowAsync(asset, AssetWorkflowReason.BranchChanged, oldBranch, currentUserId, callerIsRequester: true);
                workflowError = error;
                message += started ? ". The branch changed: the asset was sent for approval" : $". The approval did not start: {error}";
            }
            return ResponseDTO.Succeeded(message, new { asset.Id, asset.AssetId, changed, branchChanged, workflowError });
        }

        /// <summary>A D365 RequestID higher than every one used before (on any asset).</summary>
        private async Task<int> NextErpRequestIdAsync()
        {
            var max = await _context.AssetModel.IgnoreQueryFilters().MaxAsync(a => (int?)a.LastChangeRequestId) ?? 0;
            var local = _context.AssetModel.Local.Max(a => (int?)a.LastChangeRequestId) ?? 0;
            return Math.Max(max, local) + 1;
        }

        /// <summary>D365 codes of the branches (branches screen), plus the codes already used on the assets.</summary>
        private async Task<List<string>> BranchCodes() => (await Branches()).Select(b => b.Code).ToList();

        private async Task<List<AssetBranchDto>> Branches()
        {
            var list = await _context.Branches.AsNoTracking()
                .Where(b => b.ERPCode != null && b.ERPCode != "")
                .Select(b => new AssetBranchDto { Code = b.ERPCode!, Name = b.Name }).ToListAsync();
            var used = await _context.AssetModel.AsNoTracking()
                .Where(a => a.BranchCode != null && a.BranchCode != "")
                .Select(a => a.BranchCode).Distinct().ToListAsync();
            foreach (var code in used)
                if (!list.Any(b => string.Equals(b.Code, code, StringComparison.OrdinalIgnoreCase)))
                    list.Add(new AssetBranchDto { Code = code, Name = code });
            return list.GroupBy(b => b.Code.Trim(), StringComparer.OrdinalIgnoreCase).Select(g => g.First())
                .OrderBy(b => b.Code).ToList();
        }

        public async Task<ResponseDTO> BranchList() => ResponseDTO.Succeeded(_data: await Branches());

        // ------------------------------------------------------------------ approvals inbox for assets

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
                    TargetEntity = ErpOutboxQueue.Assets,
                    PageIndex = pageIndex > 0 ? pageIndex : 1,
                    PageSize = pageSize is > 0 and <= 200 ? pageSize : 25,
                },
                approver.Id, isAdmin: false);
            if (!res.IsSuccess || res.Data is not IEnumerable<WorkflowStepInstanceDto> steps) return res;

            var stepList = steps.ToList();
            var ids = stepList.Select(s => s.WorkflowInstance?.TargetEntityId ?? 0).Where(i => i > 0).Distinct().ToList();
            var assets = await _context.AssetModel.AsNoTracking().Where(x => ids.Contains(x.Id)).Select(ToDto()).ToListAsync();
            await FillExtras(assets);
            var byId = assets.ToDictionary(a => a.id);

            var list = stepList.Select(s => new AssetPendingApprovalDto
            {
                StepId = s.Id,
                WorkflowInstanceId = s.WorkflowInstanceId,
                StepOrder = s.StepOrder,
                DueAt = s.DueAt,
                IsOverdue = s.IsOverdue,
                IsDelegated = s.IsDelegated,
                RequesterName = s.RequesterUserName,
                CreatedAt = s.requestDetails?.TransDate,
                Asset = byId.TryGetValue(s.WorkflowInstance?.TargetEntityId ?? 0, out var a) ? a : null,
            }).ToList();
            return new ResponseDTO { IsSuccess = true, Message = res.Message, Data = list, DataPages = res.DataPages };
        }

        // ------------------------------------------------------------------ helpers

        private static void Check(List<string> errors, string? value, int max, string label)
        {
            if (value != null && value.Trim().Length > max) errors.Add($"{label} can't be longer than {max} characters");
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
            int read = 0, updated = 0, added = 0, keptLocal = 0, sentForApproval = 0;
            // the very first import loads the existing D365 assets: they are not "new" and are not sent for approval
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
                    else if (a.NeedsErpUpdate)
                    {
                        // corrected in LoqaHR and not sent yet: D365 still has the old values, keep ours
                        keptLocal++;
                        continue;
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
                    if ((await StartAssetWorkflowAsync(a, AssetWorkflowReason.NewAsset, null, currentUserId, callerIsRequester: false)).Started) sentForApproval++;
            return ResponseDTO.Succeeded($"{read} assets read, {updated} updated, {added} added, {sentForApproval} sent for approval, {keptLocal} kept (edited here, waiting for D365)",
                new { read, updated, added, sentForApproval, keptLocal });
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
