using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Dtos.Attendance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Attendance
{
    /// <summary>
    /// Day-by-day view of employees' work: scheduled shifts, punches, leaves, holidays, overtime.
    /// Loads everything for a set of employees and a date range in a few queries, then computes in memory.
    ///
    /// Conventions (same as the check-in endpoint): AttendanceModel.CheckInTime / CheckOutTime are the company's
    /// local wall time; a punch belongs to the day of its check-in; a shift whose end is before its start ends
    /// the next day (night shift).
    /// </summary>
    public class WorkCalendar
    {
        private readonly AppDbContext _db;

        public WorkCalendar(AppDbContext db)
        {
            _db = db;
        }

        public sealed class Person
        {
            public int Id { get; init; }
            public string? Code { get; init; }
            public string Name { get; init; } = "";
            public string? DepartmentCode { get; init; }
            public int? ManagerId { get; init; }
        }

        public sealed class Result
        {
            public Dictionary<int, List<TimesheetDayDto>> Days { get; } = new();
            public Dictionary<int, Person> People { get; } = new();
        }

        private sealed record Shift(DateTime Start, DateTime End, int GraceMinutes, int FlexMinutes);

        /// <summary>Days of <paramref name="userIds"/> from <paramref name="from"/> to <paramref name="to"/> (inclusive).</summary>
        public async Task<Result> BuildAsync(IReadOnlyCollection<int> userIds, DateTime from, DateTime to)
        {
            from = from.Date;
            to = to.Date;
            var result = new Result();
            if (userIds.Count == 0 || to < from) return result;

            var ids = userIds.Distinct().ToList();
            var toExclusive = to.AddDays(1);
            var today = DateTime.Now.Date;

            var people = await _db.Users.AsNoTracking()
                .Where(u => ids.Contains(u.Id))
                .Select(u => new Person
                {
                    Id = u.Id,
                    Code = u.UniqueId,
                    Name = (u.FirstName + " " + u.LastName).Trim(),
                    DepartmentCode = u.DepartmentCode,
                    ManagerId = u.ParentId,
                })
                .ToListAsync();
            foreach (var p in people) result.People[p.Id] = p;

            // all of them: the default schedule of an employee usually has no dates (see PickSchedule)
            var schedules = await _db.Schedules!.AsNoTracking()
                .Include(s => s.ScheduleLines)
                .Where(s => ids.Contains(s.EmployeeId) && s.Status == ScheduleStatus.Active)
                .ToListAsync();

            var punches = await _db.Attendances!.AsNoTracking()
                .Where(a => ids.Contains(a.EmployeeId) && a.CheckInTime >= from && a.CheckInTime < toExclusive)
                .Select(a => new { a.EmployeeId, a.CheckInTime, a.CheckOutTime })
                .ToListAsync();

            var leaves = await _db.LeaveRequests!.AsNoTracking()
                .Where(l => ids.Contains(l.UserId) && l.Status == RequestStatus.Approved && l.IsCanceled != true
                            && l.FromDate < toExclusive && l.ToDate >= from)
                .Select(l => new { l.UserId, From = l.FromDate, To = l.ToDate })
                .ToListAsync();

            var holidays = await _db.Holidays.AsNoTracking()
                .Where(h => h.Date >= from && h.Date < toExclusive)
                .Select(h => new { h.Date, h.Name })
                .ToListAsync();
            var holidayByDay = holidays.GroupBy(h => h.Date.Date).ToDictionary(g => g.Key, g => g.First().Name);

            var overtime = await _db.OvertimeRequests.AsNoTracking()
                .Where(o => ids.Contains(o.UserId) && o.WorkDate >= from && o.WorkDate < toExclusive
                            && (o.Status == RequestStatus.Approved || o.Status == RequestStatus.Pending))
                .Select(o => new { o.UserId, o.WorkDate, o.Kind, o.Status, o.ApprovedMinutes, o.PlannedMinutes })
                .ToListAsync();

            var pendingCorrections = await _db.AttendanceCorrections.AsNoTracking()
                .Where(c => ids.Contains(c.UserId) && c.Status == RequestStatus.Pending
                            && c.AttendanceDate >= from && c.AttendanceDate < toExclusive)
                .Select(c => new { c.UserId, c.AttendanceDate })
                .ToListAsync();

            foreach (var id in ids)
            {
                var days = new List<TimesheetDayDto>();
                var mySchedules = schedules.Where(s => s.EmployeeId == id).ToList();
                var myPunches = punches.Where(p => p.EmployeeId == id).ToList();
                var myLeaves = leaves.Where(l => l.UserId == id).ToList();
                var myOvertime = overtime.Where(o => o.UserId == id).ToList();
                var myCorrections = pendingCorrections.Where(c => c.UserId == id).Select(c => c.AttendanceDate.Date).ToHashSet();

                for (var d = from; d <= to; d = d.AddDays(1))
                {
                    var shifts = ShiftsOn(mySchedules, d);
                    var dayPunches = myPunches.Where(p => p.CheckInTime.Date == d).OrderBy(p => p.CheckInTime).ToList();
                    var row = new TimesheetDayDto
                    {
                        Date = d,
                        Scheduled = shifts.Count == 0 ? null : string.Join(", ", shifts.Select(s => $"{s.Start:HH\\:mm}-{s.End:HH\\:mm}" + (s.FlexMinutes > 0 ? $" (+{s.FlexMinutes}m)" : ""))),
                        ScheduledMinutes = shifts.Sum(s => (int)(s.End - s.Start).TotalMinutes),
                        HasPendingCorrection = myCorrections.Contains(d),
                        HasPendingOvertime = myOvertime.Any(o => o.WorkDate.Date == d && o.Status == RequestStatus.Pending),
                        Holiday = holidayByDay.TryGetValue(d, out var hn) ? hn : null,
                    };

                    // punches
                    var complete = dayPunches.Where(p => p.CheckOutTime.HasValue && p.CheckOutTime > p.CheckInTime).ToList();
                    row.WorkedMinutes = complete.Sum(p => (int)(p.CheckOutTime!.Value - p.CheckInTime).TotalMinutes);
                    if (dayPunches.Count > 0) row.FirstIn = dayPunches[0].CheckInTime.ToString("HH:mm");
                    var lastOut = complete.Select(p => p.CheckOutTime!.Value).DefaultIfEmpty().Max();
                    if (lastOut != default) row.LastOut = lastOut.ToString("HH:mm");

                    if (shifts.Count > 0 && dayPunches.Count > 0)
                    {
                        var first = shifts[0];
                        // flexible: may start up to FlexMinutes later, then must work the shift's length
                        var lateBy = (int)(dayPunches[0].CheckInTime - first.Start.AddMinutes(first.GraceMinutes + first.FlexMinutes)).TotalMinutes;
                        row.LateMinutes = Math.Max(0, lateBy);
                        if (lastOut != default)
                        {
                            row.EarlyLeaveMinutes = shifts.Any(x => x.FlexMinutes > 0)
                                ? Math.Max(0, row.ScheduledMinutes - row.WorkedMinutes)
                                : Math.Max(0, (int)(shifts[^1].End - lastOut).TotalMinutes);
                        }
                    }

                    // approved overtime / on-call
                    foreach (var o in myOvertime.Where(o => o.WorkDate.Date == d && o.Status == RequestStatus.Approved))
                    {
                        var minutes = o.ApprovedMinutes ?? o.PlannedMinutes;
                        if (o.Kind == OvertimeKind.OnCall) row.OnCallMinutes += minutes;
                        else row.OvertimeMinutes += minutes;
                    }

                    var onLeave = myLeaves.Any(l => l.From.Date <= d && l.To.Date >= d);
                    row.Status =
                        onLeave ? TimesheetDayStatus.Leave
                        : row.Holiday != null && dayPunches.Count == 0 ? TimesheetDayStatus.Holiday
                        : dayPunches.Count > 0
                            ? (dayPunches.Any(p => !p.CheckOutTime.HasValue) && d < today ? TimesheetDayStatus.MissingPunch : TimesheetDayStatus.Present)
                        : shifts.Count == 0 ? TimesheetDayStatus.OffDay
                        : d >= today ? TimesheetDayStatus.Upcoming
                        : TimesheetDayStatus.Absent;

                    days.Add(row);
                }
                result.Days[id] = days;
            }
            return result;
        }

        /// <summary>Minutes worked on <paramref name="day"/> outside the scheduled shifts (to check an overtime request).</summary>
        public async Task<int> WorkedOutsideScheduleAsync(int userId, DateTime day)
        {
            day = day.Date;
            var next = day.AddDays(1);
            var schedules = await _db.Schedules!.AsNoTracking().Include(s => s.ScheduleLines)
                .Where(s => s.EmployeeId == userId && s.Status == ScheduleStatus.Active)
                .ToListAsync();
            var punches = await _db.Attendances!.AsNoTracking()
                .Where(a => a.EmployeeId == userId && a.CheckInTime >= day && a.CheckInTime < next && a.CheckOutTime != null)
                .Select(a => new { a.CheckInTime, CheckOutTime = a.CheckOutTime!.Value })
                .ToListAsync();

            var shifts = ShiftsOn(schedules, day);
            var outside = 0;
            foreach (var p in punches.Where(p => p.CheckOutTime > p.CheckInTime))
            {
                var worked = (p.CheckOutTime - p.CheckInTime).TotalMinutes;
                var inside = shifts.Sum(s => Overlap(p.CheckInTime, p.CheckOutTime, s.Start, s.End));
                outside += (int)Math.Max(0, worked - inside);
            }
            return outside;
        }

        /// <summary>
        /// The schedule that applies on <paramref name="day"/>, by the same rule as AppUser.Schedule (used at check-in):
        /// a dated schedule that covers the day (FromDate &lt;= day &lt; ToDate), a shift-rotation week first, then the latest;
        /// otherwise the employee's default schedule, which has no dates (created with the employee).
        /// Unlike AppUser.Schedule, a dated schedule is never used outside its dates.
        /// </summary>
        public static ScheduleModel? PickSchedule(IEnumerable<ScheduleModel> schedules, DateTime day)
        {
            day = day.Date;
            var list = schedules.ToList();
            var dated = list
                .Where(s => s.ToDate > s.FromDate && s.FromDate.Date <= day && s.ToDate.Date > day)
                .OrderByDescending(s => s.ShiftAssignmentId != null)   // a shift-rotation week first
                .ThenByDescending(s => s.Id)
                .FirstOrDefault();
            if (dated != null) return dated;
            // a dated schedule outside its dates (e.g. a past rotation week) does not apply
            return list.Where(s => s.ToDate <= s.FromDate).OrderBy(s => s.Id).FirstOrDefault();
        }

        /// <summary>Shifts of a day from the schedule that applies on it (off days give none).</summary>
        private static List<Shift> ShiftsOn(List<ScheduleModel> schedules, DateTime day)
        {
            var schedule = PickSchedule(schedules, day);
            if (schedule?.ScheduleLines == null) return new List<Shift>();
            return schedule.ScheduleLines
                .Where(l => l.DayOfWeekID == day.DayOfWeek && !l.IsOffDay && !l.IsVirtualOffDay)
                .OrderBy(l => l.StartTime)
                .Select(l =>
                {
                    var start = day.Add(l.StartTime);
                    var end = day.Add(l.EndTime);
                    if (end <= start) end = end.AddDays(1);   // night shift
                    return new Shift(start, end, Math.Max(0, l.GraceMinutes), Math.Max(0, l.FlexMinutes));
                })
                .ToList();
        }

        private static double Overlap(DateTime aStart, DateTime aEnd, DateTime bStart, DateTime bEnd)
        {
            var start = aStart > bStart ? aStart : bStart;
            var end = aEnd < bEnd ? aEnd : bEnd;
            return end > start ? (end - start).TotalMinutes : 0;
        }

        // ------------------------------------------------------------------ summaries

        public static TimesheetSummaryDto Summarize(Person? person, int userId, int year, int month, List<TimesheetDayDto> days) => new()
        {
            UserId = userId,
            WorkerCode = person?.Code,
            WorkerName = person?.Name,
            DepartmentCode = person?.DepartmentCode,
            Year = year,
            Month = month,
            ScheduledDays = days.Count(d => d.ScheduledMinutes > 0 && d.Status != TimesheetDayStatus.Holiday && d.Status != TimesheetDayStatus.Leave),
            PresentDays = days.Count(d => d.Status == TimesheetDayStatus.Present),
            AbsentDays = days.Count(d => d.Status == TimesheetDayStatus.Absent),
            MissingPunchDays = days.Count(d => d.Status == TimesheetDayStatus.MissingPunch),
            LeaveDays = days.Count(d => d.Status == TimesheetDayStatus.Leave),
            WorkedMinutes = days.Sum(d => d.WorkedMinutes),
            ScheduledMinutes = days.Where(d => d.Status != TimesheetDayStatus.Holiday && d.Status != TimesheetDayStatus.Leave).Sum(d => d.ScheduledMinutes),
            LateMinutes = days.Sum(d => d.LateMinutes),
            EarlyLeaveMinutes = days.Sum(d => d.EarlyLeaveMinutes),
            OvertimeMinutes = days.Sum(d => d.OvertimeMinutes),
            OnCallMinutes = days.Sum(d => d.OnCallMinutes),
            PendingCorrections = days.Count(d => d.HasPendingCorrection),
            PendingOvertime = days.Count(d => d.HasPendingOvertime),
        };
    }
}
