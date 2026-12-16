using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Dtos.Attendance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Attendance
{
    /// <summary>
    /// Monthly timesheet: per-day view of an employee's month, the team list for managers / HR,
    /// and the monthly approval (which snapshots the totals and locks the month against new corrections / overtime).
    /// </summary>
    public interface ITimesheetService
    {
        Task<ResponseDTO> GetMine(int userId, int year, int month);
        Task<ResponseDTO> GetTeam(int currentUserId, bool isHr, int year, int month, string? departmentCode, string? status);
        Task<ResponseDTO> GetEmployee(int currentUserId, bool isHr, int userId, int year, int month);
        Task<ResponseDTO> Decide(int currentUserId, bool isHr, TimesheetDecisionDto dto, RequestStatus decision);
        Task<ResponseDTO> Reopen(int currentUserId, bool isHr, TimesheetDecisionDto dto);
    }

    public class TimesheetService : ITimesheetService
    {
        private const string Ok = "Done";
        private readonly AppDbContext _db;
        private readonly WorkCalendar _calendar;

        public TimesheetService(AppDbContext db, WorkCalendar calendar)
        {
            _db = db;
            _calendar = calendar;
        }

        public async Task<ResponseDTO> GetMine(int userId, int year, int month)
        {
            if (!ValidMonth(year, month)) return ResponseDTO.Error("Month is not valid");
            var details = await Details(new List<int> { userId }, year, month);
            return ResponseDTO.Succeeded(Ok, details.FirstOrDefault());
        }

        public async Task<ResponseDTO> GetTeam(int currentUserId, bool isHr, int year, int month, string? departmentCode, string? status)
        {
            if (!ValidMonth(year, month)) return ResponseDTO.Error("Month is not valid");
            var users = _db.Users.AsNoTracking().Where(u => u.Status == UserStatus.Active);
            if (!isHr) users = users.Where(u => u.ParentId == currentUserId);
            if (!string.IsNullOrWhiteSpace(departmentCode)) users = users.Where(u => u.DepartmentCode == departmentCode);
            var ids = await users.Select(u => u.Id).Take(3000).ToListAsync();

            var rows = (await Details(ids, year, month))
                .Select(d => { d.Days = new(); return (TimesheetSummaryDto)d; })
                .Where(d => string.IsNullOrWhiteSpace(status) || string.Equals(d.PeriodStatus, status, StringComparison.OrdinalIgnoreCase))
                .OrderBy(d => d.WorkerName)
                .ToList();
            return ResponseDTO.Succeeded(Ok, rows);
        }

        public async Task<ResponseDTO> GetEmployee(int currentUserId, bool isHr, int userId, int year, int month)
        {
            if (!ValidMonth(year, month)) return ResponseDTO.Error("Month is not valid");
            if (userId != currentUserId && !await CanManage(currentUserId, isHr, userId))
                return ResponseDTO.Error("You can't view this employee's timesheet");
            var details = await Details(new List<int> { userId }, year, month);
            return details.Count == 0 ? ResponseDTO.Error("Employee not found") : ResponseDTO.Succeeded(Ok, details[0]);
        }

        public async Task<ResponseDTO> Decide(int currentUserId, bool isHr, TimesheetDecisionDto dto, RequestStatus decision)
        {
            if (dto == null || !ValidMonth(dto.Year, dto.Month)) return ResponseDTO.Error("Month is not valid");
            var ids = (dto.UserIds ?? new()).Distinct().ToList();
            if (ids.Count == 0) return ResponseDTO.Error("Select at least one employee");
            if (decision == RequestStatus.Rejected && string.IsNullOrWhiteSpace(dto.Comment))
                return ResponseDTO.Error("Write the reason of the rejection");
            if ((dto.Comment ?? "").Length > 500) return ResponseDTO.Error("Comment can't be longer than 500 characters");
            var monthEnd = new DateTime(dto.Year, dto.Month, 1).AddMonths(1);
            if (decision == RequestStatus.Approved && monthEnd > DateTime.Now.Date.AddDays(1))
                return ResponseDTO.Error("A month can be approved after it ends");

            var errors = new List<string>();
            foreach (var id in ids)
            {
                if (id == currentUserId && !isHr) errors.Add("You can't approve your own timesheet");
                else if (!await CanManage(currentUserId, isHr, id)) errors.Add($"Employee {id}: not in your team");
            }
            if (errors.Count > 0) return ResponseDTO.ErrorData(errors[0], errors.Distinct().ToList());

            var details = await Details(ids, dto.Year, dto.Month);
            foreach (var d in details)
            {
                if (d.PeriodStatus == nameof(RequestStatus.Approved))
                    errors.Add($"{d.WorkerName}: already approved");
                else if (decision == RequestStatus.Approved && (d.PendingCorrections > 0 || d.PendingOvertime > 0))
                    errors.Add($"{d.WorkerName}: has pending corrections / overtime requests");
            }
            if (errors.Count > 0) return ResponseDTO.ErrorData(errors[0], errors);

            var periods = await _db.TimesheetPeriods
                .Where(p => ids.Contains(p.UserId) && p.Year == dto.Year && p.Month == dto.Month)
                .ToDictionaryAsync(p => p.UserId);
            var now = DateTime.UtcNow;
            foreach (var d in details)
            {
                if (!periods.TryGetValue(d.UserId, out var p))
                {
                    p = new TimesheetPeriodModel { UserId = d.UserId, Year = dto.Year, Month = dto.Month, CreatedBy = currentUserId };
                    _db.TimesheetPeriods.Add(p);
                }
                p.Status = decision;
                p.Comment = dto.Comment?.Trim();
                p.ApprovedBy = currentUserId;
                p.ApprovedOn = now;
                p.UpdatedBy = currentUserId;
                p.ScheduledDays = d.ScheduledDays;
                p.PresentDays = d.PresentDays;
                p.AbsentDays = d.AbsentDays;
                p.MissingPunchDays = d.MissingPunchDays;
                p.LeaveDays = d.LeaveDays;
                p.WorkedMinutes = d.WorkedMinutes;
                p.LateMinutes = d.LateMinutes;
                p.EarlyLeaveMinutes = d.EarlyLeaveMinutes;
                p.OvertimeMinutes = d.OvertimeMinutes;
                p.OnCallMinutes = d.OnCallMinutes;
            }
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded(decision == RequestStatus.Approved ? "Approved" : "Rejected", details.Count);
        }

        /// <summary>HR only: back to Open, so corrections / overtime of that month are accepted again.</summary>
        public async Task<ResponseDTO> Reopen(int currentUserId, bool isHr, TimesheetDecisionDto dto)
        {
            if (!isHr) return ResponseDTO.Error("Only HR can reopen a timesheet");
            if (dto == null || !ValidMonth(dto.Year, dto.Month)) return ResponseDTO.Error("Month is not valid");
            var ids = (dto.UserIds ?? new()).Distinct().ToList();

            // the attendance deductions of the month were taken from these timesheets
            var lockedByPayroll = await _db.AttendancePayrollLines.AsNoTracking()
                .AnyAsync(l => ids.Contains(l.UserId) && l.Run!.Year == dto.Year && l.Run.Month == dto.Month
                               && l.Run.Status != AttendancePayrollRunStatus.Draft);
            if (lockedByPayroll)
                return ResponseDTO.Error("The attendance payroll of this month is approved or sent. Reopen it first (possible until it is sent).");

            var periods = await _db.TimesheetPeriods
                .Where(p => ids.Contains(p.UserId) && p.Year == dto.Year && p.Month == dto.Month && p.Status != RequestStatus.Pending)
                .ToListAsync();
            if (periods.Count == 0) return ResponseDTO.Error("Nothing to reopen");
            foreach (var p in periods)
            {
                p.Status = RequestStatus.Pending;
                p.Comment = string.IsNullOrWhiteSpace(dto.Comment) ? "Reopened" : dto.Comment.Trim();
                p.ApprovedBy = null;
                p.ApprovedOn = null;
                p.UpdatedBy = currentUserId;
            }
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Reopened", periods.Count);
        }

        // ------------------------------------------------------------------ helpers

        private static bool ValidMonth(int year, int month) => year is >= 2000 and <= 2100 && month is >= 1 and <= 12;

        private async Task<bool> CanManage(int currentUserId, bool isHr, int userId) =>
            isHr || await _db.Users.AnyAsync(u => u.Id == userId && u.ParentId == currentUserId);

        private async Task<List<TimesheetDetailsDto>> Details(List<int> ids, int year, int month)
        {
            var from = new DateTime(year, month, 1);
            var to = from.AddMonths(1).AddDays(-1);
            var cal = await _calendar.BuildAsync(ids, from, to);

            var periods = await _db.TimesheetPeriods.AsNoTracking()
                .Where(p => ids.Contains(p.UserId) && p.Year == year && p.Month == month)
                .ToListAsync();
            var approverIds = periods.Where(p => p.ApprovedBy.HasValue).Select(p => p.ApprovedBy!.Value).Distinct().ToList();
            var approvers = await _db.Users.AsNoTracking().Where(u => approverIds.Contains(u.Id))
                .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName })
                .ToDictionaryAsync(u => u.Id, u => u.Name.Trim());

            var list = new List<TimesheetDetailsDto>();
            foreach (var id in ids)
            {
                if (!cal.People.TryGetValue(id, out var person)) continue;
                var days = cal.Days[id];
                var s = WorkCalendar.Summarize(person, id, year, month, days);
                var d = new TimesheetDetailsDto { Days = days };
                Copy(s, d);

                var p = periods.FirstOrDefault(x => x.UserId == id);
                if (p != null && p.Status != RequestStatus.Pending)
                {
                    d.PeriodStatus = p.Status.ToString();
                    d.ApprovedOn = p.ApprovedOn;
                    d.ApprovedByName = p.ApprovedBy.HasValue && approvers.TryGetValue(p.ApprovedBy.Value, out var n) ? n : null;
                }
                d.Comment = p?.Comment;
                if (p?.Status == RequestStatus.Approved)
                {
                    // the approved figures are the snapshot taken at approval time
                    d.ScheduledDays = p.ScheduledDays;
                    d.PresentDays = p.PresentDays;
                    d.AbsentDays = p.AbsentDays;
                    d.MissingPunchDays = p.MissingPunchDays;
                    d.LeaveDays = p.LeaveDays;
                    d.WorkedMinutes = p.WorkedMinutes;
                    d.LateMinutes = p.LateMinutes;
                    d.EarlyLeaveMinutes = p.EarlyLeaveMinutes;
                    d.OvertimeMinutes = p.OvertimeMinutes;
                    d.OnCallMinutes = p.OnCallMinutes;
                }
                list.Add(d);
            }
            return list;
        }

        private static void Copy(TimesheetSummaryDto s, TimesheetSummaryDto d)
        {
            foreach (var prop in typeof(TimesheetSummaryDto).GetProperties())
                if (prop.CanWrite) prop.SetValue(d, prop.GetValue(s));
        }
    }
}
