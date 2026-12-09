using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Dtos.Employee;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Employee
{
    /// <summary>
    /// Provisioning requests: devices, accounts, access, desk... for an employee (new joiner, transfer, rehire).
    /// A manager (for a direct report) or HR asks; the request goes through the workflow "ProvisioningRequests";
    /// once approved each item is handled by its party (IT, Administration, Security...) — the people set as
    /// onboarding party assignees, or HR when nobody is set.
    /// </summary>
    public interface IProvisioningService
    {
        Task<ResponseDTO> GetRequests(int currentUserId, bool isHr, RequestStatus? status);
        Task<ResponseDTO> GetMyItems(int currentUserId, bool isHr, bool openOnly);
        Task<ResponseDTO> Create(CreateProvisioningRequest dto, int currentUserId, bool isHr);
        Task<ResponseDTO> Cancel(int id, int currentUserId, bool isHr);
        Task<ResponseDTO> UpdateItem(UpdateProvisioningItem dto, int currentUserId, bool isHr);
    }

    public class ProvisioningService : IProvisioningService
    {
        private const string Ok = "Done";
        private readonly AppDbContext _db;
        private readonly IWorkflowEngineService _workflow;

        public ProvisioningService(AppDbContext db, IWorkflowEngineService workflow)
        {
            _db = db;
            _workflow = workflow;
        }

        /// <summary>Who handles an item of this kind when the requester did not say.</summary>
        public static OnboardingParty DefaultParty(ProvisioningKind kind) => kind switch
        {
            ProvisioningKind.Laptop or ProvisioningKind.Phone or ProvisioningKind.EmailAccount or ProvisioningKind.SystemAccess => OnboardingParty.It,
            ProvisioningKind.AccessCard => OnboardingParty.Security,
            _ => OnboardingParty.Administration,
        };

        public async Task<ResponseDTO> GetRequests(int currentUserId, bool isHr, RequestStatus? status)
        {
            var q = _db.ProvisioningRequests.AsNoTracking().Include(r => r.Items).AsQueryable();
            if (!isHr)
            {
                var team = _db.Users.Where(u => u.ParentId == currentUserId).Select(u => u.Id);
                q = q.Where(r => r.CreatedBy == currentUserId || team.Contains(r.UserId) || r.UserId == currentUserId);
            }
            if (status.HasValue) q = q.Where(r => r.Status == status);
            var rows = await q.OrderByDescending(r => r.Id).Take(1000).ToListAsync();
            var parties = await MyPartiesAsync(currentUserId);
            return ResponseDTO.Succeeded(Ok, await ToDtos(rows, currentUserId, isHr, parties));
        }

        /// <summary>Items waiting for me (my parties), or every open item for HR.</summary>
        public async Task<ResponseDTO> GetMyItems(int currentUserId, bool isHr, bool openOnly)
        {
            var parties = await MyPartiesAsync(currentUserId);
            var q = _db.ProvisioningItems.AsNoTracking().Include(i => i.Request)
                .Where(i => i.Status != ProvisioningItemStatus.Waiting && i.Status != ProvisioningItemStatus.Cancelled);
            if (!isHr) q = q.Where(i => parties.Contains(i.Party));
            if (openOnly) q = q.Where(i => i.Status == ProvisioningItemStatus.Open);
            var items = await q.OrderBy(i => i.Request!.NeededBy).Take(1000).ToListAsync();

            var ids = items.Select(i => i.Request!.UserId).Concat(items.Select(i => i.HandledBy ?? 0)).Where(i => i > 0).Distinct().ToList();
            var names = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => (u.FirstName + " " + u.LastName).Trim());
            return ResponseDTO.Succeeded(Ok, items.Select(i => ToItemDto(i, names, isHr || parties.Contains(i.Party))).ToList());
        }

        public async Task<ResponseDTO> Create(CreateProvisioningRequest dto, int currentUserId, bool isHr)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var user = await _db.Users.AsNoTracking().Where(u => u.Id == dto.UserId).Select(u => new { u.Id, u.ParentId, u.Status }).FirstOrDefaultAsync();
            if (user == null) return ResponseDTO.Error("Employee not found");
            if (!isHr && user.ParentId != currentUserId) return ResponseDTO.Error("Only HR or the employee's manager can request this");

            var errors = new List<string>();
            var neededBy = TimeRequestHelpers.ParseDate(dto.NeededBy);
            var notes = (dto.Notes ?? "").Trim();
            var items = dto.Items ?? new();
            if (user.Status != UserStatus.Active) errors.Add("The employee is not active");
            if (neededBy == null) errors.Add("Needed-by date is required (yyyy-MM-dd)");
            else if (neededBy < DateTime.Now.Date) errors.Add("The needed-by date can't be in the past");
            if (notes.Length > 500) errors.Add("Notes can't be longer than 500 characters");
            if (items.Count == 0) errors.Add("Add at least one item");
            if (items.Count > 20) errors.Add("At most 20 items per request");
            foreach (var (it, n) in items.Select((it, n) => (it, n + 1)))
            {
                if (!Enum.IsDefined(it.Kind)) errors.Add($"Item {n}: type is not valid");
                if (it.Party.HasValue && !Enum.IsDefined(it.Party.Value)) errors.Add($"Item {n}: the party is not valid");
                if ((it.Details ?? "").Trim().Length > 300) errors.Add($"Item {n}: details can't be longer than 300 characters");
                if (it.Kind == ProvisioningKind.Other && string.IsNullOrWhiteSpace(it.Details)) errors.Add($"Item {n}: describe what is needed");
            }
            if (errors.Count > 0) return ResponseDTO.ErrorData(errors.Count == 1 ? errors[0] : "Validation failed", errors);

            var entity = new ProvisioningRequestModel
            {
                UserId = dto.UserId,
                NeededBy = neededBy!.Value,
                Notes = notes.Length == 0 ? null : notes,
                Status = RequestStatus.Pending,
                CreatedBy = currentUserId,
                UpdatedBy = currentUserId,
                Items = items.Select(i => new ProvisioningItemModel
                {
                    Kind = i.Kind,
                    Details = string.IsNullOrWhiteSpace(i.Details) ? null : i.Details.Trim(),
                    Party = i.Party ?? DefaultParty(i.Kind),
                    Status = ProvisioningItemStatus.Waiting,
                }).ToList(),
            };
            _db.ProvisioningRequests.Add(entity);
            await _db.SaveChangesAsync();

            var started = await _workflow.StartWorkflowAsync(WorkFlowTypeName.ProvisioningRequests, entity.Id, currentUserId, null);
            if (!started.IsSuccess)
            {
                _db.ProvisioningRequests.Remove(entity);
                await _db.SaveChangesAsync();
                return ResponseDTO.Error(string.IsNullOrEmpty(started.Message) ? "The approval could not start" : started.Message);
            }
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> Cancel(int id, int currentUserId, bool isHr)
        {
            var r = await _db.ProvisioningRequests.Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null || (!isHr && r.CreatedBy != currentUserId)) return ResponseDTO.Error("Request not found");
            if (r.Status != RequestStatus.Pending) return ResponseDTO.Error("Only a pending request can be cancelled");
            var res = await _workflow.CancelWorkflowAsync(WorkFlowTypeName.ProvisioningRequests, id, currentUserId, "Cancelled by the requester");
            if (!res.IsSuccess) r.Status = RequestStatus.Cancelled;
            foreach (var i in r.Items.Where(i => i.Status == ProvisioningItemStatus.Waiting)) i.Status = ProvisioningItemStatus.Cancelled;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Cancelled");
        }

        public async Task<ResponseDTO> UpdateItem(UpdateProvisioningItem dto, int currentUserId, bool isHr)
        {
            var item = await _db.ProvisioningItems.Include(i => i.Request).FirstOrDefaultAsync(i => i.Id == (dto == null ? 0 : dto.Id));
            if (item == null) return ResponseDTO.Error("Item not found");
            if (!isHr && !(await MyPartiesAsync(currentUserId)).Contains(item.Party)) return ResponseDTO.Error("This item is handled by another team");
            if (item.Status is ProvisioningItemStatus.Waiting or ProvisioningItemStatus.Cancelled) return ResponseDTO.Error("The request is not approved");
            if (dto!.Status is not (ProvisioningItemStatus.Open or ProvisioningItemStatus.Done or ProvisioningItemStatus.NotPossible))
                return ResponseDTO.Error("Status is not valid");
            var reference = (dto.Reference ?? "").Trim();
            var notes = (dto.Notes ?? "").Trim();
            if (reference.Length > 100) return ResponseDTO.Error("Reference can't be longer than 100 characters");
            if (notes.Length > 300) return ResponseDTO.Error("Notes can't be longer than 300 characters");
            if (dto.Status == ProvisioningItemStatus.NotPossible && notes.Length == 0) return ResponseDTO.Error("Write why it is not possible");

            item.Status = dto.Status;
            item.Reference = reference.Length == 0 ? item.Reference : reference;
            item.Notes = notes.Length == 0 ? item.Notes : notes;
            item.HandledBy = dto.Status == ProvisioningItemStatus.Open ? null : currentUserId;
            item.HandledAt = dto.Status == ProvisioningItemStatus.Open ? null : DateTime.UtcNow;
            item.UpdatedBy = currentUserId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok);
        }

        private async Task<List<OnboardingParty>> MyPartiesAsync(int userId) =>
            await _db.OnboardingPartyAssignees.AsNoTracking().Where(a => a.UserId == userId).Select(a => a.Party).Distinct().ToListAsync();

        private async Task<List<ProvisioningRequestDto>> ToDtos(List<ProvisioningRequestModel> rows, int currentUserId, bool isHr, List<OnboardingParty> parties)
        {
            var ids = rows.SelectMany(r => new[] { r.UserId, r.CreatedBy ?? 0 }.Concat(r.Items.Select(i => i.HandledBy ?? 0))).Where(i => i > 0).Distinct().ToList();
            var people = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName })
                .ToDictionaryAsync(u => u.Id);
            var names = people.ToDictionary(p => p.Key, p => p.Value.Name.Trim());
            return rows.Select(r =>
            {
                people.TryGetValue(r.UserId, out var p);
                var active = r.Items.Where(i => i.Status != ProvisioningItemStatus.Cancelled).ToList();
                return new ProvisioningRequestDto
                {
                    Id = r.Id,
                    UserId = r.UserId,
                    WorkerCode = p?.UniqueId,
                    WorkerName = p?.Name.Trim(),
                    NeededBy = r.NeededBy,
                    Notes = r.Notes,
                    Status = r.Status,
                    RequestedByName = r.CreatedBy.HasValue && names.TryGetValue(r.CreatedBy.Value, out var rb) ? rb : null,
                    CreatedAt = r.CreatedAt,
                    Total = active.Count,
                    Done = active.Count(i => i.Status is ProvisioningItemStatus.Done or ProvisioningItemStatus.NotPossible),
                    Items = r.Items.OrderBy(i => i.Id).Select(i => ToItemDto(i, names, isHr || parties.Contains(i.Party), r)).ToList(),
                };
            }).ToList();
        }

        private static ProvisioningItemDto ToItemDto(ProvisioningItemModel i, Dictionary<int, string> names, bool canHandle, ProvisioningRequestModel? request = null)
        {
            var r = request ?? i.Request;
            return new ProvisioningItemDto
            {
                Id = i.Id,
                RequestId = i.RequestId,
                Kind = i.Kind,
                Details = i.Details,
                Party = i.Party,
                Status = i.Status,
                Reference = i.Reference,
                HandledByName = i.HandledBy.HasValue && names.TryGetValue(i.HandledBy.Value, out var h) ? h : null,
                HandledAt = i.HandledAt,
                Notes = i.Notes,
                CanHandle = canHandle && i.Status is ProvisioningItemStatus.Open or ProvisioningItemStatus.Done or ProvisioningItemStatus.NotPossible,
                UserId = r?.UserId ?? 0,
                WorkerName = r != null && names.TryGetValue(r.UserId, out var w) ? w : null,
                NeededBy = r?.NeededBy ?? default,
            };
        }
    }

    /// <summary>On approval the items are opened for their parties (and the handlers notified); otherwise cancelled.</summary>
    public class ProvisioningWorkflow : IWorkflowDecisionHandler, IWorkflowRequestDetailsProvider
    {
        private readonly AppDbContext _db;
        private readonly IPushNotification _push;

        public ProvisioningWorkflow(AppDbContext db, IPushNotification push)
        {
            _db = db;
            _push = push;
        }

        public bool Handles(string targetEntity) => targetEntity == WorkFlowTypeName.ProvisioningRequests;

        public async Task OnDecisionAsync(string targetEntity, int entityId, RequestStatus status, int? actionByUserId)
        {
            var r = await _db.ProvisioningRequests.IgnoreQueryFilters().Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == entityId);
            if (r == null) return;
            var approved = status == RequestStatus.Approved;
            foreach (var i in r.Items.Where(i => i.Status == ProvisioningItemStatus.Waiting))
                i.Status = approved ? ProvisioningItemStatus.Open : ProvisioningItemStatus.Cancelled;
            if (!approved) return;

            // tell the handlers (party assignees; HR / admin when a party has nobody)
            var parties = r.Items.Select(i => i.Party).Distinct().ToList();
            var handlers = await _db.OnboardingPartyAssignees.IgnoreQueryFilters()
                .Where(a => a.TenantId == r.TenantId && parties.Contains(a.Party)).Select(a => new { a.Party, a.UserId }).ToListAsync();
            var targets = handlers.Select(h => h.UserId).ToHashSet();
            if (parties.Any(p => handlers.All(h => h.Party != p)))
            {
                var hr = await (from ur in _db.UserRoles
                                join role in _db.Roles on ur.RoleId equals role.Id
                                join u in _db.Users.IgnoreQueryFilters() on ur.UserId equals u.Id
                                where role.Name == "hr" && u.TenantId == r.TenantId && u.Status == UserStatus.Active
                                select u.Id).ToListAsync();
                targets.UnionWith(hr);
            }
            var name = (await _db.Users.IgnoreQueryFilters().Where(u => u.Id == r.UserId).Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync() ?? "").Trim();
            foreach (var t in targets)
            {
                try { await _push.SendPushToUser(t, $"طلب تجهيز معتمد لـ {name} قبل {r.NeededBy:yyyy-MM-dd} | Provisioning for {name} by {r.NeededBy:yyyy-MM-dd}", "HR", LoqaHR.Access.Models.NotiTypeEnum.Workflow); }
                catch { /* a failed push must not stop the decision */ }
            }
        }

        public async Task<RequestDataDTO?> GetDetailsAsync(string targetEntity, int entityId)
        {
            var r = await _db.ProvisioningRequests.IgnoreQueryFilters().AsNoTracking().Include(x => x.Items).FirstOrDefaultAsync(x => x.Id == entityId);
            if (r == null) return null;
            var name = (await _db.Users.IgnoreQueryFilters().Where(u => u.Id == r.UserId).Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync() ?? "").Trim();
            var lines = new List<string> { $"Employee {name}", $"Needed by {r.NeededBy:yyyy-MM-dd}" };
            lines.AddRange(r.Items.OrderBy(i => i.Id).Select(i => $"- {i.Kind}" + (i.Details != null ? $": {i.Details}" : "") + $" ({i.Party})"));
            if (!string.IsNullOrWhiteSpace(r.Notes)) lines.Add($"Notes {r.Notes}");
            return new RequestDataDTO
            {
                Status = r.Status.ToString(),
                TransDate = r.CreatedAt,
                RequestType = "Provisioning request",
                Title = $"Provisioning: {name} ({r.Items.Count} items)",
                UserName = name,
                RequestInfo = string.Join(Environment.NewLine, lines),
            };
        }
    }
}
