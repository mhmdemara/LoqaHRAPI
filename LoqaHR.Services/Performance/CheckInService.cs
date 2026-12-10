using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Performance;
using LoqaHR.Dtos.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Performance
{
    /// <summary>One-to-one meetings: the manager records them, the employee reads and acknowledges with a comment.</summary>
    public interface ICheckInService
    {
        /// <param name="userId">An employee's meetings (his manager / HR / himself); null = mine (as employee and as manager).</param>
        Task<ResponseDTO> List(int? userId, PerfCaller caller);
        Task<ResponseDTO> Save(SaveCheckInDto dto, PerfCaller caller);
        Task<ResponseDTO> Delete(int id, PerfCaller caller);
        Task<ResponseDTO> Acknowledge(AcknowledgeDto dto, PerfCaller caller);
    }

    public class CheckInService : ICheckInService
    {
        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;

        public CheckInService(AppDbContext db, PerformanceCore core)
        {
            _db = db;
            _core = core;
        }

        public async Task<ResponseDTO> List(int? userId, PerfCaller caller)
        {
            var q = _db.CheckIns.AsNoTracking().AsQueryable();
            if (userId.HasValue)
            {
                if (!await _core.CanSeeAsync(caller, userId.Value)) return ResponseDTO.Error("Employee not found");
                q = q.Where(c => c.UserId == userId);
            }
            else q = q.Where(c => c.UserId == caller.UserId || c.ManagerId == caller.UserId);
            var rows = await q.OrderByDescending(c => c.MeetingDate).ThenByDescending(c => c.Id).Take(500).ToListAsync();
            var goalIds = rows.Where(r => r.GoalId.HasValue).Select(r => r.GoalId!.Value).Distinct().ToList();
            var goals = await _db.Goals.AsNoTracking().Where(g => goalIds.Contains(g.Id)).ToDictionaryAsync(g => g.Id, g => g.Title);
            var people = await _core.PeopleAsync(rows.SelectMany(r => new int?[] { r.UserId, r.ManagerId }));
            return ResponseDTO.Succeeded(PerformanceCore.Ok, rows.Select(r => new CheckInDto
            {
                Id = r.Id,
                Employee = PerformanceCore.Person(people, r.UserId),
                ManagerName = PerformanceCore.Name(people, r.ManagerId),
                MeetingDate = r.MeetingDate,
                GoalId = r.GoalId,
                GoalTitle = r.GoalId.HasValue ? goals.GetValueOrDefault(r.GoalId.Value) : null,
                Summary = r.Summary,
                ActionItems = r.ActionItems,
                EmployeeComment = r.EmployeeComment,
                AcknowledgedAt = r.AcknowledgedAt,
                IsMine = r.UserId == caller.UserId,
                CanEdit = r.ManagerId == caller.UserId && r.AcknowledgedAt == null,
            }).ToList());
        }

        public async Task<ResponseDTO> Save(SaveCheckInDto dto, PerfCaller caller)
        {
            if (!await _core.CanManageAsync(caller, dto.UserId)) return ResponseDTO.Error("Check-ins are recorded by the manager");
            var date = PerformanceCore.Date(dto.MeetingDate);
            var summary = PerformanceCore.Clean(dto.Summary, 3000);
            var errors = new List<string>();
            if (date == null) errors.Add("Meeting date is required");
            else if (date > DateTime.UtcNow.Date.AddDays(1)) errors.Add("The meeting date can't be in the future");
            if (summary == null) errors.Add("Write what was discussed");
            if (dto.GoalId.HasValue && !await _db.Goals.AnyAsync(g => g.Id == dto.GoalId && g.Plan != null && g.Plan.UserId == dto.UserId))
                errors.Add("The goal is not one of the employee's goals");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            CheckInModel row;
            if (dto.Id > 0)
            {
                var found = await _db.CheckIns.FirstOrDefaultAsync(c => c.Id == dto.Id);
                if (found == null || found.ManagerId != caller.UserId) return ResponseDTO.Error("Check-in not found");
                if (found.AcknowledgedAt != null) return ResponseDTO.Error("The employee already acknowledged this check-in");
                if (found.UserId != dto.UserId) return ResponseDTO.Error("The employee of a check-in can't change");
                row = found;
            }
            else
            {
                row = new CheckInModel { UserId = dto.UserId, ManagerId = caller.UserId, CreatedBy = caller.UserId };
                _db.CheckIns.Add(row);
            }
            row.MeetingDate = date!.Value;
            row.GoalId = dto.GoalId;
            row.Summary = summary!;
            row.ActionItems = PerformanceCore.Clean(dto.ActionItems, 2000);
            row.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            if (dto.Id == 0)
                await _core.NotifyAsync(dto.UserId, "سجّل مديرك ملخص لقاء المتابعة: اطلع عليه وأضف تعليقك", "Your manager recorded a check-in: read it and add your comment");
            return ResponseDTO.Succeeded("Saved", row.Id);
        }

        public async Task<ResponseDTO> Delete(int id, PerfCaller caller)
        {
            var row = await _db.CheckIns.FirstOrDefaultAsync(c => c.Id == id);
            if (row == null || (row.ManagerId != caller.UserId && !caller.IsHr)) return ResponseDTO.Error("Check-in not found");
            if (row.AcknowledgedAt != null && !caller.IsHr) return ResponseDTO.Error("The employee already acknowledged this check-in");
            _db.CheckIns.Remove(row);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        public async Task<ResponseDTO> Acknowledge(AcknowledgeDto dto, PerfCaller caller)
        {
            var row = await _db.CheckIns.FirstOrDefaultAsync(c => c.Id == dto.Id);
            if (row == null || row.UserId != caller.UserId) return ResponseDTO.Error("Check-in not found");
            if (row.AcknowledgedAt != null) return ResponseDTO.Error("Already acknowledged");
            row.AcknowledgedAt = DateTime.UtcNow;
            row.EmployeeComment = PerformanceCore.Clean(dto.Comment, 2000);
            row.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }
    }
}
