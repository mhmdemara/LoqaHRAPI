using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Dtos.Employee;
using LoqaHR.Services.Attendance;
using Microsoft.EntityFrameworkCore;
using LoqaHR.Services.Settings;

namespace LoqaHR.Services.Employee
{
    /// <summary>
    /// Leaving employees: the exit interview (filled by the employee, or HR on his behalf), the handover tasks
    /// (knowledge transfer to colleagues) and an overview of every leaver (last day, interview, handover, clearance).
    /// Clearance can't be requested while handover tasks are open (company setting Employee.ClearanceRequiresHandover, default true).
    /// </summary>
    public interface IExitService
    {
        Task<ResponseDTO> GetLeavers(int currentUserId, bool isHr, bool includePast);
        Task<ResponseDTO> GetExitInterviews(ExitInterviewStatus? status);
        Task<ResponseDTO> GetMyExitInterview(int userId);
        Task<ResponseDTO> SubmitExitInterview(SubmitExitInterview dto, int currentUserId, bool isHr);
        Task<ResponseDTO> SkipExitInterview(int id, int currentUserId);

        Task<ResponseDTO> GetHandover(int leaverId, int currentUserId, bool isHr);
        Task<ResponseDTO> GetMyHandover(int currentUserId);
        Task<ResponseDTO> SaveHandover(SaveHandoverTask dto, int currentUserId, bool isHr);
        Task<ResponseDTO> SetHandoverStatus(SetHandoverStatus dto, int currentUserId, bool isHr);
        Task<ResponseDTO> DeleteHandover(int id, int currentUserId, bool isHr);

        /// <summary>Error text when the employee still has open handover tasks (null = clearance can go on).</summary>
        Task<string?> ClearanceBlockAsync(int userId);
    }

    public class ExitService : IExitService
    {
        private const string Ok = "Done";
        private readonly AppDbContext _db;
        private readonly IPushNotification _push;
        private readonly ITenantSettings _settings;

        public ExitService(AppDbContext db, IPushNotification push, ITenantSettings settings)
        {
            _db = db;
            _push = push;
            _settings = settings;
        }

        // ================================================================== leavers

        public async Task<ResponseDTO> GetLeavers(int currentUserId, bool isHr, bool includePast)
        {
            var today = DateTime.Now.Date;
            var from = includePast ? today.AddDays(-180) : today.AddDays(-30);
            var resignations = await _db.ResignationRequest!.AsNoTracking()
                .Where(r => r.Status == RequestStatus.Approved && r.LastWorkingDate >= from)
                .Select(r => new { r.UserId, r.Id, Last = r.LastWorkingDate, Source = ExitSource.Resignation })
                .ToListAsync();
            var terminations = await _db.EmployeeActions.AsNoTracking()
                .Where(a => a.Kind == EmployeeActionKind.Termination && a.Status == RequestStatus.Approved && a.EffectiveDate >= from)
                .Select(a => new { a.UserId, a.Id, Last = a.EffectiveDate, Source = ExitSource.Termination })
                .ToListAsync();
            var all = resignations.Concat(terminations)
                .GroupBy(x => x.UserId).Select(g => g.OrderByDescending(x => x.Last).First()).ToList();

            var ids = all.Select(x => x.UserId).ToList();
            var people = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName, u.DepartmentCode, u.ParentId })
                .ToDictionaryAsync(u => u.Id);
            if (!isHr) all = all.Where(x => people.TryGetValue(x.UserId, out var p) && p.ParentId == currentUserId).ToList();

            var managerIds = people.Values.Where(p => p.ParentId.HasValue).Select(p => p.ParentId!.Value).Distinct().ToList();
            var managers = await _db.Users.AsNoTracking().Where(u => managerIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => (u.FirstName + " " + u.LastName).Trim());
            var interviews = await _db.ExitInterviews.AsNoTracking().Where(e => ids.Contains(e.UserId)).ToListAsync();
            var handover = await _db.HandoverTasks.AsNoTracking().Where(h => ids.Contains(h.UserId) && h.Status != HandoverStatus.Cancelled)
                .GroupBy(h => h.UserId).Select(g => new { g.Key, Open = g.Count(x => x.Status == HandoverStatus.Open), Done = g.Count(x => x.Status == HandoverStatus.Done) })
                .ToDictionaryAsync(x => x.Key);
            var clearances = await _db.MZYClearance!.AsNoTracking().Where(c => ids.Contains(c.UserId))
                .OrderByDescending(c => c.Id).Select(c => new { c.UserId, c.WorkflowState }).ToListAsync();

            var list = all.Select(x =>
            {
                people.TryGetValue(x.UserId, out var p);
                var interview = interviews.FirstOrDefault(e => e.Source == x.Source && e.SourceId == x.Id);
                handover.TryGetValue(x.UserId, out var h);
                return new LeaverDto
                {
                    UserId = x.UserId,
                    WorkerCode = p?.UniqueId,
                    WorkerName = p?.Name.Trim(),
                    DepartmentCode = p?.DepartmentCode,
                    ManagerName = p?.ParentId != null && managers.TryGetValue(p.ParentId.Value, out var mn) ? mn : null,
                    Source = x.Source,
                    SourceId = x.Id,
                    LastWorkingDate = x.Last,
                    DaysLeft = (int)(x.Last.Date - today).TotalDays,
                    ExitInterviewId = interview?.Id,
                    ExitInterviewStatus = interview?.Status,
                    HandoverOpen = h?.Open ?? 0,
                    HandoverDone = h?.Done ?? 0,
                    ClearanceState = clearances.FirstOrDefault(c => c.UserId == x.UserId)?.WorkflowState.ToString(),
                    CanManage = isHr || p?.ParentId == currentUserId,
                };
            }).OrderBy(l => l.LastWorkingDate).ToList();
            return ResponseDTO.Succeeded(Ok, list);
        }

        // ================================================================== exit interviews

        public async Task<ResponseDTO> GetExitInterviews(ExitInterviewStatus? status)
        {
            var q = _db.ExitInterviews.AsNoTracking().AsQueryable();
            if (status.HasValue) q = q.Where(e => e.Status == status);
            var rows = await q.OrderByDescending(e => e.LastWorkingDate).Take(2000).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToDtos(rows));
        }

        public async Task<ResponseDTO> GetMyExitInterview(int userId)
        {
            var rows = await _db.ExitInterviews.AsNoTracking().Where(e => e.UserId == userId && e.Status == ExitInterviewStatus.Pending)
                .OrderByDescending(e => e.Id).Take(1).ToListAsync();
            return ResponseDTO.Succeeded(Ok, (await ToDtos(rows)).FirstOrDefault());
        }

        public async Task<ResponseDTO> SubmitExitInterview(SubmitExitInterview dto, int currentUserId, bool isHr)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var e = await _db.ExitInterviews.FirstOrDefaultAsync(x => x.Id == dto.Id);
            if (e == null || (!isHr && e.UserId != currentUserId)) return ResponseDTO.Error("Exit interview not found");
            if (e.Status != ExitInterviewStatus.Pending) return ResponseDTO.Error("This exit interview is already closed");

            var errors = new List<string>();
            if (dto.MainReason == null || !Enum.IsDefined(dto.MainReason.Value)) errors.Add("Choose the main reason for leaving");
            foreach (var (v, n) in new[] { (dto.RateManagement, "Management"), (dto.RateEnvironment, "Work environment"), (dto.RateCompensation, "Compensation"), (dto.RateGrowth, "Growth") })
                if (v is < 1 or > 5 || v == null) errors.Add($"{n}: rate 1 to 5");
            var comments = (dto.Comments ?? "").Trim();
            if (comments.Length > 2000) errors.Add("Comments can't be longer than 2000 characters");
            if (errors.Count > 0) return ResponseDTO.ErrorData(errors.Count == 1 ? errors[0] : "Validation failed", errors);

            e.MainReason = dto.MainReason;
            e.RateManagement = dto.RateManagement;
            e.RateEnvironment = dto.RateEnvironment;
            e.RateCompensation = dto.RateCompensation;
            e.RateGrowth = dto.RateGrowth;
            e.WouldRecommend = dto.WouldRecommend;
            e.WouldReturn = dto.WouldReturn;
            e.Comments = comments.Length == 0 ? null : comments;
            e.Status = ExitInterviewStatus.Completed;
            e.SubmittedAt = DateTime.UtcNow;
            e.SubmittedBy = currentUserId;
            e.UpdatedBy = currentUserId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Submitted");
        }

        public async Task<ResponseDTO> SkipExitInterview(int id, int currentUserId)
        {
            var e = await _db.ExitInterviews.FirstOrDefaultAsync(x => x.Id == id);
            if (e == null) return ResponseDTO.Error("Exit interview not found");
            if (e.Status != ExitInterviewStatus.Pending) return ResponseDTO.Error("This exit interview is already closed");
            e.Status = ExitInterviewStatus.Skipped;
            e.UpdatedBy = currentUserId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Skipped");
        }

        private async Task<List<ExitInterviewDto>> ToDtos(List<ExitInterviewModel> rows)
        {
            var ids = rows.SelectMany(r => new[] { r.UserId, r.SubmittedBy ?? 0 }).Where(i => i > 0).Distinct().ToList();
            var people = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
                .Select(u => new { u.Id, u.UniqueId, Name = u.FirstName + " " + u.LastName, u.DepartmentCode })
                .ToDictionaryAsync(u => u.Id);
            return rows.Select(e =>
            {
                people.TryGetValue(e.UserId, out var p);
                return new ExitInterviewDto
                {
                    Id = e.Id,
                    UserId = e.UserId,
                    WorkerCode = p?.UniqueId,
                    WorkerName = p?.Name.Trim(),
                    DepartmentCode = p?.DepartmentCode,
                    Source = e.Source,
                    LastWorkingDate = e.LastWorkingDate,
                    Status = e.Status,
                    MainReason = e.MainReason,
                    RateManagement = e.RateManagement,
                    RateEnvironment = e.RateEnvironment,
                    RateCompensation = e.RateCompensation,
                    RateGrowth = e.RateGrowth,
                    WouldRecommend = e.WouldRecommend,
                    WouldReturn = e.WouldReturn,
                    Comments = e.Comments,
                    SubmittedAt = e.SubmittedAt,
                    SubmittedByName = e.SubmittedBy.HasValue && people.TryGetValue(e.SubmittedBy.Value, out var s) ? s.Name.Trim() : null,
                };
            }).ToList();
        }

        // ================================================================== handover

        public async Task<ResponseDTO> GetHandover(int leaverId, int currentUserId, bool isHr)
        {
            var leaver = await _db.Users.AsNoTracking().Where(u => u.Id == leaverId).Select(u => new { u.Id, u.ParentId }).FirstOrDefaultAsync();
            if (leaver == null) return ResponseDTO.Error("Employee not found");
            var manage = isHr || leaver.ParentId == currentUserId;
            var q = _db.HandoverTasks.AsNoTracking().Where(h => h.UserId == leaverId);
            if (!manage && leaverId != currentUserId) q = q.Where(h => h.ReceiverId == currentUserId);
            var rows = await q.OrderBy(h => h.Status).ThenBy(h => h.DueDate).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToHandoverDtos(rows, currentUserId, isHr));
        }

        /// <summary>Tasks I hand over (leaving) or receive.</summary>
        public async Task<ResponseDTO> GetMyHandover(int currentUserId)
        {
            var rows = await _db.HandoverTasks.AsNoTracking()
                .Where(h => (h.UserId == currentUserId || h.ReceiverId == currentUserId) && h.Status != HandoverStatus.Cancelled)
                .OrderBy(h => h.Status).ThenBy(h => h.DueDate).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ToHandoverDtos(rows, currentUserId, false));
        }

        public async Task<ResponseDTO> SaveHandover(SaveHandoverTask dto, int currentUserId, bool isHr)
        {
            if (dto == null) return ResponseDTO.Error("Invalid data");
            var leaver = await _db.Users.AsNoTracking().Where(u => u.Id == dto.UserId).Select(u => new { u.Id, u.ParentId, Name = u.FirstName + " " + u.LastName }).FirstOrDefaultAsync();
            if (leaver == null) return ResponseDTO.Error("Employee not found");
            if (!isHr && leaver.ParentId != currentUserId) return ResponseDTO.Error("Only HR or the employee's manager can plan the handover");

            var errors = new List<string>();
            var title = (dto.Title ?? "").Trim();
            var description = (dto.Description ?? "").Trim();
            var due = string.IsNullOrWhiteSpace(dto.DueDate) ? null : TimeRequestHelpers.ParseDate(dto.DueDate);
            if (title.Length == 0) errors.Add("Title is required");
            else if (title.Length > 200) errors.Add("Title can't be longer than 200 characters");
            if (description.Length > 1000) errors.Add("Description can't be longer than 1000 characters");
            if (!string.IsNullOrWhiteSpace(dto.DueDate) && due == null) errors.Add("Due date is not valid (yyyy-MM-dd)");
            if (dto.ReceiverId.HasValue)
            {
                if (dto.ReceiverId == dto.UserId) errors.Add("The receiver can't be the leaving employee");
                else if (!await _db.Users.AnyAsync(u => u.Id == dto.ReceiverId && u.Status == UserStatus.Active)) errors.Add("The receiver was not found or is inactive");
            }
            if (errors.Count > 0) return ResponseDTO.ErrorData(errors.Count == 1 ? errors[0] : "Validation failed", errors);

            HandoverTaskModel entity;
            var notifyReceiver = false;
            if (dto.Id is > 0)
            {
                var found = await _db.HandoverTasks.FirstOrDefaultAsync(h => h.Id == dto.Id && h.UserId == dto.UserId);
                if (found == null) return ResponseDTO.Error("Task not found");
                if (found.Status != HandoverStatus.Open) return ResponseDTO.Error("Only an open task can be edited");
                entity = found;
                notifyReceiver = dto.ReceiverId.HasValue && dto.ReceiverId != found.ReceiverId;
                entity.UpdatedBy = currentUserId;
            }
            else
            {
                entity = new HandoverTaskModel { UserId = dto.UserId, Status = HandoverStatus.Open, CreatedBy = currentUserId, UpdatedBy = currentUserId };
                _db.HandoverTasks.Add(entity);
                notifyReceiver = dto.ReceiverId.HasValue;
            }
            entity.Title = title;
            entity.Description = description.Length == 0 ? null : description;
            entity.ReceiverId = dto.ReceiverId;
            entity.DueDate = due;
            await _db.SaveChangesAsync();

            if (notifyReceiver) await SafePush(dto.ReceiverId!.Value, $"مهمة تسليم من {leaver.Name.Trim()}: {title} | Handover from {leaver.Name.Trim()}: {title}");
            await SafePush(dto.UserId, $"مهمة تسليم جديدة: {title} | New handover task: {title}");
            return ResponseDTO.Succeeded(Ok, entity.Id);
        }

        public async Task<ResponseDTO> SetHandoverStatus(SetHandoverStatus dto, int currentUserId, bool isHr)
        {
            var h = await _db.HandoverTasks.FirstOrDefaultAsync(x => x.Id == (dto == null ? 0 : dto.Id));
            if (h == null) return ResponseDTO.Error("Task not found");
            var managerId = await _db.Users.Where(u => u.Id == h.UserId).Select(u => u.ParentId).FirstOrDefaultAsync();
            var manage = isHr || managerId == currentUserId;
            if (!manage && h.UserId != currentUserId && h.ReceiverId != currentUserId) return ResponseDTO.Error("Task not found");
            if (!Enum.IsDefined(dto!.Status)) return ResponseDTO.Error("Status is not valid");
            if (dto.Status == HandoverStatus.Cancelled && !manage) return ResponseDTO.Error("Only HR or the manager can cancel a task");
            var notes = (dto.Notes ?? "").Trim();
            if (notes.Length > 500) return ResponseDTO.Error("Notes can't be longer than 500 characters");

            h.Status = dto.Status;
            h.DoneAt = dto.Status == HandoverStatus.Done ? DateTime.UtcNow : null;
            h.DoneBy = dto.Status == HandoverStatus.Done ? currentUserId : null;
            if (notes.Length > 0) h.Notes = notes;
            h.UpdatedBy = currentUserId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(Ok);
        }

        public async Task<ResponseDTO> DeleteHandover(int id, int currentUserId, bool isHr)
        {
            var h = await _db.HandoverTasks.FirstOrDefaultAsync(x => x.Id == id);
            if (h == null) return ResponseDTO.Error("Task not found");
            var managerId = await _db.Users.Where(u => u.Id == h.UserId).Select(u => u.ParentId).FirstOrDefaultAsync();
            if (!isHr && managerId != currentUserId) return ResponseDTO.Error("Task not found");
            if (h.Status == HandoverStatus.Done) return ResponseDTO.Error("A completed task is kept: cancel it instead");
            _db.HandoverTasks.Remove(h);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        public async Task<string?> ClearanceBlockAsync(int userId)
        {
            if (!(await _settings.CurrentAsync()).Bool(TenantSettingsCatalog.Keys.ClearanceRequiresHandover)) return null;
            var open = await _db.HandoverTasks.CountAsync(h => h.UserId == userId && h.Status == HandoverStatus.Open);
            return open == 0 ? null : $"{open} handover task(s) are still open: complete the handover before the clearance";
        }

        private async Task<List<HandoverTaskDto>> ToHandoverDtos(List<HandoverTaskModel> rows, int currentUserId, bool isHr)
        {
            var ids = rows.SelectMany(r => new[] { r.UserId, r.ReceiverId ?? 0, r.DoneBy ?? 0 }).Where(i => i > 0).Distinct().ToList();
            var people = await _db.Users.AsNoTracking().Where(u => ids.Contains(u.Id))
                .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName, u.ParentId })
                .ToDictionaryAsync(u => u.Id);
            var today = DateTime.Now.Date;
            return rows.Select(h =>
            {
                people.TryGetValue(h.UserId, out var leaver);
                var manage = isHr || leaver?.ParentId == currentUserId;
                return new HandoverTaskDto
                {
                    Id = h.Id,
                    UserId = h.UserId,
                    LeaverName = leaver?.Name.Trim(),
                    Title = h.Title,
                    Description = h.Description,
                    ReceiverId = h.ReceiverId,
                    ReceiverName = h.ReceiverId.HasValue && people.TryGetValue(h.ReceiverId.Value, out var r) ? r.Name.Trim() : null,
                    DueDate = h.DueDate,
                    Status = h.Status,
                    DoneAt = h.DoneAt,
                    DoneByName = h.DoneBy.HasValue && people.TryGetValue(h.DoneBy.Value, out var d) ? d.Name.Trim() : null,
                    Notes = h.Notes,
                    IsOverdue = h.Status == HandoverStatus.Open && h.DueDate.HasValue && h.DueDate < today,
                    CanUpdate = h.Status != HandoverStatus.Cancelled && (manage || h.UserId == currentUserId || h.ReceiverId == currentUserId),
                    CanEdit = manage && h.Status == HandoverStatus.Open,
                };
            }).ToList();
        }

        private async Task SafePush(int userId, string message)
        {
            try { await _push.SendPushToUser(userId, message, "HR", LoqaHR.Access.Models.NotiTypeEnum.Workflow); }
            catch { /* a failed push must not fail the request */ }
        }
    }
}
