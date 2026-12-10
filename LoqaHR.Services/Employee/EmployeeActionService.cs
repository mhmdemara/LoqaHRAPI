using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Dtos.Employee;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Employee
{
    /// <summary>
    /// Promotions, terminations and rehires: requested by HR (a manager can request a promotion for a direct report),
    /// approved through the workflow "EmployeeActions", applied on the effective date (<see cref="EmployeeActionApplier"/>).
    /// </summary>
    public interface IEmployeeActionService
    {
        Task<ResponseDTO> GetList(int currentUserId, bool isHr, EmployeeActionKind? kind, RequestStatus? status, int? userId);
        Task<ResponseDTO> GetEmployeeJob(int userId, int currentUserId, bool isHr);
        Task<ResponseDTO> Create(CreateEmployeeAction dto, int currentUserId, bool isHr);
        Task<ResponseDTO> Cancel(int id, int currentUserId, bool isHr);

        /// <summary>Approved actions whose date has come (daily job). Current company. Returns how many.</summary>
        Task<int> ApplyDueAsync();
    }

    public class EmployeeActionService : IEmployeeActionService
    {
        private const string Ok = "Done";
        private readonly AppDbContext _db;
        private readonly IWorkflowEngineService _workflow;

        public EmployeeActionService(AppDbContext db, IWorkflowEngineService workflow)
        {
            _db = db;
            _workflow = workflow;
        }

        public async Task<ResponseDTO> GetList(int currentUserId, bool isHr, EmployeeActionKind? kind, RequestStatus? status, int? userId)
        {
            var q = _db.EmployeeActions.AsNoTracking().AsQueryable();
            if (!isHr)
            {
                var team = _db.Users.Where(u => u.ParentId == currentUserId).Select(u => u.Id);
                q = q.Where(a => a.CreatedBy == currentUserId || team.Contains(a.UserId));
            }
            if (kind.HasValue) q = q.Where(a => a.Kind == kind);
            if (status.HasValue) q = q.Where(a => a.Status == status);
            if (userId.HasValue) q = q.Where(a => a.UserId == userId);
            var rows = await q.OrderByDescending(a => a.Id).Take(2000).ToListAsync();

            var ids = rows.SelectMany(r => new[] { r.UserId, r.NewManagerId ?? 0, r.OldManagerId ?? 0, r.CreatedBy ?? 0 }).Where(i => i > 0).Distinct().ToList();
            var people = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName })
                .ToDictionaryAsync(u => u.Id);
            string? Name(int? id) => id.HasValue && people.TryGetValue(id.Value, out var p) ? p.Name.Trim() : null;

            return ResponseDTO.Succeeded(Ok, rows.Select(a => new EmployeeActionDto
            {
                Id = a.Id,
                UserId = a.UserId,
                WorkerCode = people.TryGetValue(a.UserId, out var w) ? w.UniqueId : null,
                WorkerName = Name(a.UserId),
                Kind = a.Kind,
                EffectiveDate = a.EffectiveDate,
                Reason = a.Reason,
                TerminationReason = a.TerminationReason,
                NewJobTitle = a.NewJobTitle,
                NewDepartmentCode = a.NewDepartmentCode,
                NewManagerName = Name(a.NewManagerId),
                NewBasicSalary = a.NewBasicSalary,
                OldJobTitle = a.OldJobTitle,
                OldDepartmentCode = a.OldDepartmentCode,
                OldManagerName = Name(a.OldManagerId),
                OldBasicSalary = a.OldBasicSalary,
                Status = a.Status,
                CreatedAt = a.CreatedAt,
                RequestedByName = Name(a.CreatedBy),
                ApprovedOn = a.ApprovedOn,
                AppliedAt = a.AppliedAt,
                IsScheduled = a.Status == RequestStatus.Approved && a.AppliedAt == null,
            }).ToList());
        }

        public async Task<ResponseDTO> GetEmployeeJob(int userId, int currentUserId, bool isHr)
        {
            var u = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId);
            if (u == null || (!isHr && u.ParentId != currentUserId)) return ResponseDTO.Error("Employee not found");
            var manager = u.ParentId.HasValue
                ? await _db.Users.AsNoTracking().Where(x => x.Id == u.ParentId).Select(x => x.FirstName + " " + x.LastName).FirstOrDefaultAsync()
                : null;
            return ResponseDTO.Succeeded(Ok, new EmployeeJobDto
            {
                UserId = u.Id,
                WorkerCode = u.UniqueId,
                WorkerName = (u.FirstName + " " + u.LastName).Trim(),
                JobTitle = u.JobName,
                DepartmentCode = u.DepartmentCode,
                ManagerId = u.ParentId,
                ManagerName = manager?.Trim(),
                BasicSalary = isHr ? u.BaseSalary : null,
                IsActive = u.Status == UserStatus.Active,
                DateOfJoining = u.DateOfJoining,
            });
        }

        public async Task<ResponseDTO> Create(CreateEmployeeAction dto, int currentUserId, bool isHr)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var errors = new List<string>();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == dto.UserId);
            var effective = TimeRequestHelpers.ParseDate(dto.EffectiveDate);
            var reason = (dto.Reason ?? "").Trim();
            var title = Clean(dto.NewJobTitle);
            var dept = Clean(dto.NewDepartmentCode);
            var today = DateTime.Now.Date;

            if (user == null) return ResponseDTO.Error("Employee not found");
            if (!Enum.IsDefined(dto.Kind)) errors.Add("Action type is not valid");
            if (!isHr && !(dto.Kind == EmployeeActionKind.Promotion && user.ParentId == currentUserId))
                return ResponseDTO.Error("Only HR can request this. A manager can request a promotion for a direct report.");
            if (user.Id == currentUserId) errors.Add("You can't request this for yourself");
            if (effective == null) errors.Add("Effective date is required (yyyy-MM-dd)");
            else if (effective < today.AddDays(-30)) errors.Add("The effective date can be at most 30 days in the past");
            else if (effective > today.AddYears(1)) errors.Add("The effective date can be at most one year ahead");
            if (reason.Length > 500) errors.Add("Reason can't be longer than 500 characters");
            if ((title ?? "").Length > 100) errors.Add("Job title can't be longer than 100 characters");
            if (dto.NewBasicSalary is < 0 or > 10_000_000) errors.Add("Basic salary must be between 0 and 10,000,000");
            if (!isHr && dto.NewBasicSalary.HasValue) errors.Add("Only HR can set the salary");

            switch (dto.Kind)
            {
                case EmployeeActionKind.Promotion:
                    if (user.Status != UserStatus.Active) errors.Add("The employee is not active");
                    if (title == null && dept == null && dto.NewManagerId == null && dto.NewBasicSalary == null)
                        errors.Add("Change at least one of: job title, department, manager, salary");
                    break;
                case EmployeeActionKind.Termination:
                    if (user.Status != UserStatus.Active) errors.Add("The employee is not active");
                    if (dto.TerminationReason == null || !Enum.IsDefined(dto.TerminationReason.Value)) errors.Add("Choose the termination reason");
                    if (reason.Length == 0) errors.Add("Write the details of the termination");
                    break;
                case EmployeeActionKind.Rehire:
                    if (user.Status == UserStatus.Active) errors.Add("The employee is already active");
                    break;
            }
            if (dto.NewManagerId.HasValue)
            {
                if (dto.NewManagerId == user.Id) errors.Add("The employee can't be his own manager");
                else if (!await _db.Users.AnyAsync(u => u.Id == dto.NewManagerId && u.Status == UserStatus.Active)) errors.Add("The new manager was not found or is inactive");
                else if (await ReportsToAsync(dto.NewManagerId.Value, user.Id)) errors.Add("The new manager reports to this employee");
            }
            if (dept != null && await _db.Departments.AnyAsync() && !await _db.Departments.AnyAsync(d => d.Code == dept))
                errors.Add($"Department \"{dept}\" not found");
            if (errors.Count > 0) return Fail(errors);

            if (await _db.EmployeeActions.AnyAsync(a => a.UserId == user.Id && (a.Status == RequestStatus.Pending
                                                         || (a.Status == RequestStatus.Approved && a.AppliedAt == null))))
                return ResponseDTO.Error("The employee already has a pending or scheduled action");

            var entity = new EmployeeActionRequestModel
            {
                UserId = user.Id,
                Kind = dto.Kind,
                EffectiveDate = effective!.Value,
                Reason = reason.Length == 0 ? null : reason,
                TerminationReason = dto.Kind == EmployeeActionKind.Termination ? dto.TerminationReason : null,
                NewJobTitle = dto.Kind == EmployeeActionKind.Termination ? null : title,
                NewDepartmentCode = dto.Kind == EmployeeActionKind.Termination ? null : dept,
                NewManagerId = dto.Kind == EmployeeActionKind.Termination ? null : dto.NewManagerId,
                NewBasicSalary = dto.Kind == EmployeeActionKind.Termination ? null : dto.NewBasicSalary,
                OldJobTitle = user.JobName,
                OldDepartmentCode = user.DepartmentCode,
                OldManagerId = user.ParentId,
                OldBasicSalary = user.BaseSalary,
                Status = RequestStatus.Pending,
                CreatedBy = currentUserId,
                UpdatedBy = currentUserId,
            };
            _db.EmployeeActions.Add(entity);
            await _db.SaveChangesAsync();

            var started = await _workflow.StartWorkflowAsync(WorkFlowTypeName.EmployeeActions, entity.Id, currentUserId, null);
            if (!started.IsSuccess)
            {
                _db.EmployeeActions.Remove(entity);
                await _db.SaveChangesAsync();
                return ResponseDTO.Error(string.IsNullOrEmpty(started.Message) ? "The approval could not start" : started.Message);
            }
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> Cancel(int id, int currentUserId, bool isHr)
        {
            var a = await _db.EmployeeActions.FirstOrDefaultAsync(x => x.Id == id);
            if (a == null || (!isHr && a.CreatedBy != currentUserId)) return ResponseDTO.Error("Request not found");
            if (a.Status == RequestStatus.Pending)
            {
                var res = await _workflow.CancelWorkflowAsync(WorkFlowTypeName.EmployeeActions, id, currentUserId, "Cancelled by the requester");
                if (!res.IsSuccess) a.Status = RequestStatus.Cancelled;
            }
            else if (a.Status == RequestStatus.Approved && a.AppliedAt == null && isHr)
            {
                // approved but not effective yet: HR can still call it off
                a.Status = RequestStatus.Cancelled;
                a.UpdatedBy = currentUserId;
                if (a.Kind == EmployeeActionKind.Termination)
                {
                    var exit = await _db.ExitInterviews.FirstOrDefaultAsync(e => e.Source == ExitSource.Termination && e.SourceId == a.Id && e.Status == ExitInterviewStatus.Pending);
                    if (exit != null) _db.ExitInterviews.Remove(exit);
                }
            }
            else return ResponseDTO.Error("Only a pending or scheduled request can be cancelled");
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Cancelled");
        }

        public async Task<int> ApplyDueAsync()
        {
            var today = DateTime.Now.Date;
            var due = await _db.EmployeeActions
                .Where(a => a.Status == RequestStatus.Approved && a.AppliedAt == null && a.EffectiveDate <= today)
                .ToListAsync();
            foreach (var a in due) await EmployeeActionApplier.ApplyAsync(_db, a, null);
            await _db.SaveChangesAsync();
            return due.Count;
        }

        /// <summary>True when <paramref name="managerId"/> is below <paramref name="employeeId"/> in the hierarchy (a loop).</summary>
        private async Task<bool> ReportsToAsync(int managerId, int employeeId)
        {
            var seen = new HashSet<int>();
            int? current = managerId;
            while (current.HasValue && seen.Add(current.Value) && seen.Count < 50)
            {
                var parent = await _db.Users.Where(u => u.Id == current).Select(u => u.ParentId).FirstOrDefaultAsync();
                if (parent == employeeId) return true;
                current = parent;
            }
            return false;
        }

        private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private static ResponseDTO Fail(List<string> errors) =>
            ResponseDTO.ErrorData(errors.Count == 1 ? errors[0] : "Validation failed", errors);
    }

    /// <summary>Writes an approved action to the employee. Never saves (the caller does).</summary>
    public static class EmployeeActionApplier
    {

        /// <summary>
        /// A salary change also updates the basic-salary line of the contract active on the effective day
        /// (added when the contract has no basic line yet).
        /// </summary>
        private static async Task SetContractBasicSalaryAsync(AppDbContext db, int tenantId, int userId, decimal amount, DateTime day)
        {
            var contract = await db.EmployeeContracts.IgnoreQueryFilters()
                .Where(c => c.TenantId == tenantId && c.UserId == userId && c.Status == ContractStatus.Active
                            && c.StartDate <= day && (c.EndDate == null || c.EndDate >= day))
                .OrderByDescending(c => c.StartDate).FirstOrDefaultAsync();
            var basic = await db.SalaryCodes.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.IsBasic);
            if (contract == null || basic == null) return;
            var line = await db.EmployeeContractSalaryLines.IgnoreQueryFilters()
                .FirstOrDefaultAsync(l => l.ContractId == contract.Id && l.SalaryCodeId == basic.Id);
            if (line != null) line.Amount = amount;
            else db.EmployeeContractSalaryLines.Add(new EmployeeContractSalaryLineModel { TenantId = tenantId, ContractId = contract.Id, SalaryCodeId = basic.Id, Amount = amount });
        }

        public static async Task ApplyAsync(AppDbContext db, EmployeeActionRequestModel a, int? actorId)
        {
            if (a.AppliedAt != null) return;
            var user = await db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == a.UserId);
            if (user == null) return;
            var day = a.EffectiveDate.Date;

            switch (a.Kind)
            {
                case EmployeeActionKind.Promotion:
                case EmployeeActionKind.Rehire:
                    if (a.NewJobTitle != null) { user.JobName = a.NewJobTitle; user.Designation = a.NewJobTitle; }
                    if (a.NewDepartmentCode != null) user.DepartmentCode = a.NewDepartmentCode;
                    if (a.NewManagerId.HasValue) user.ParentId = a.NewManagerId;
                    if (a.NewBasicSalary.HasValue)
                    {
                        user.BaseSalary = a.NewBasicSalary;
                        await SetContractBasicSalaryAsync(db, a.TenantId, a.UserId, a.NewBasicSalary.Value, day);
                    }
                    if (a.Kind == EmployeeActionKind.Rehire)
                    {
                        user.Status = UserStatus.Active;
                        user.SuspendedDate = DateTime.MaxValue;
                        user.DateOfJoining = day;
                    }
                    break;

                case EmployeeActionKind.Termination:
                    user.Status = UserStatus.InActive;
                    user.SuspendedDate = day;
                    foreach (var c in await db.EmployeeContracts.IgnoreQueryFilters()
                                 .Where(c => c.TenantId == a.TenantId && c.UserId == a.UserId && c.Status == ContractStatus.Active).ToListAsync())
                    {
                        c.Status = ContractStatus.Ended;
                        c.EndDate = c.EndDate.HasValue && c.EndDate < day ? c.EndDate : day;
                    }
                    foreach (var p in await db.Probations.IgnoreQueryFilters()
                                 .Where(p => p.TenantId == a.TenantId && p.UserId == a.UserId
                                             && (p.Status == ProbationStatus.InProgress || p.Status == ProbationStatus.UnderReview)).ToListAsync())
                    {
                        p.Status = ProbationStatus.Terminated;
                        p.DecidedAt = DateTime.UtcNow;
                    }
                    foreach (var s in await db.ShiftAssignments.IgnoreQueryFilters()
                                 .Where(s => s.TenantId == a.TenantId && s.UserId == a.UserId && s.IsActive && (s.EndDate == null || s.EndDate > day)).ToListAsync())
                        s.EndDate = day < s.StartDate ? s.StartDate : day;
                    break;
            }
            user.UpdatedAt = DateTime.Now;
            a.AppliedAt = DateTime.UtcNow;
            if (actorId.HasValue) a.UpdatedBy = actorId;
        }

        /// <summary>Opens the exit interview of a leaving employee (once per source).</summary>
        public static async Task OpenExitInterviewAsync(AppDbContext db, int tenantId, int userId, ExitSource source, int sourceId, DateTime lastDay)
        {
            if (await db.ExitInterviews.IgnoreQueryFilters().AnyAsync(e => e.Source == source && e.SourceId == sourceId)) return;
            db.ExitInterviews.Add(new ExitInterviewModel
            {
                TenantId = tenantId,
                UserId = userId,
                Source = source,
                SourceId = sourceId,
                LastWorkingDate = lastDay.Date,
                Status = ExitInterviewStatus.Pending,
            });
        }
    }

    /// <summary>
    /// Workflow side of employee actions (apply when the date has come, open the exit interview of a termination)
    /// and of resignations (open the exit interview when approved). Inbox details for employee actions.
    /// </summary>
    public class EmployeeActionWorkflow : IWorkflowDecisionHandler, IWorkflowRequestDetailsProvider
    {
        private readonly AppDbContext _db;

        public EmployeeActionWorkflow(AppDbContext db)
        {
            _db = db;
        }

        public bool Handles(string targetEntity) =>
            targetEntity == WorkFlowTypeName.EmployeeActions || targetEntity == WorkFlowTypeName.ResignationRequests;

        public async Task OnDecisionAsync(string targetEntity, int entityId, RequestStatus status, int? actionByUserId)
        {
            if (status != RequestStatus.Approved) return;

            if (targetEntity == WorkFlowTypeName.ResignationRequests)
            {
                var r = await _db.ResignationRequest!.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == entityId);
                if (r != null) await EmployeeActionApplier.OpenExitInterviewAsync(_db, r.TenantId, r.UserId, ExitSource.Resignation, r.Id, r.LastWorkingDate);
                return;
            }

            var a = await _db.EmployeeActions.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == entityId);
            if (a == null) return;
            if (a.Kind == EmployeeActionKind.Termination)
                await EmployeeActionApplier.OpenExitInterviewAsync(_db, a.TenantId, a.UserId, ExitSource.Termination, a.Id, a.EffectiveDate);
            if (a.EffectiveDate.Date <= DateTime.Now.Date)
                await EmployeeActionApplier.ApplyAsync(_db, a, actionByUserId);
        }

        public async Task<RequestDataDTO?> GetDetailsAsync(string targetEntity, int entityId)
        {
            if (targetEntity != WorkFlowTypeName.EmployeeActions) return null;
            var a = await _db.EmployeeActions.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == entityId);
            if (a == null) return null;
            var ids = new[] { a.UserId, a.NewManagerId ?? 0, a.OldManagerId ?? 0 };
            var names = await _db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => ids.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => (u.FirstName + " " + u.LastName).Trim());
            string N(int? id) => id.HasValue && names.TryGetValue(id.Value, out var n) ? n : "-";

            var kind = a.Kind switch
            {
                EmployeeActionKind.Promotion => "Promotion / job change",
                EmployeeActionKind.Termination => "Termination",
                _ => "Rehire",
            };
            var lines = new List<string> { $"Employee {N(a.UserId)}", $"Effective {a.EffectiveDate:yyyy-MM-dd}" };
            if (a.Kind == EmployeeActionKind.Termination) lines.Add($"Reason {a.TerminationReason}");
            if (a.NewJobTitle != null) lines.Add($"Job title {a.OldJobTitle ?? "-"} -> {a.NewJobTitle}");
            if (a.NewDepartmentCode != null) lines.Add($"Department {a.OldDepartmentCode ?? "-"} -> {a.NewDepartmentCode}");
            if (a.NewManagerId.HasValue) lines.Add($"Manager {N(a.OldManagerId)} -> {N(a.NewManagerId)}");
            if (a.NewBasicSalary.HasValue) lines.Add($"Basic salary {a.OldBasicSalary?.ToString("0.##") ?? "-"} -> {a.NewBasicSalary:0.##}");
            if (!string.IsNullOrWhiteSpace(a.Reason)) lines.Add($"Details {a.Reason}");

            return new RequestDataDTO
            {
                Status = a.Status.ToString(),
                TransDate = a.CreatedAt,
                RequestType = kind,
                Title = $"{kind}: {N(a.UserId)} ({a.EffectiveDate:yyyy-MM-dd})",
                UserName = N(a.UserId),
                RequestInfo = string.Join(Environment.NewLine, lines),
            };
        }
    }
}
