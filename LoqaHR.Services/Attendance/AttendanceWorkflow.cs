using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Attendance
{
    /// <summary>
    /// Workflow side of the time & attendance requests:
    ///  - on final approval of a punch correction, writes the times to the attendance record of that day
    ///    (creates the record when there was no punch);
    ///  - on approval of overtime / on-call, fixes the approved minutes;
    ///  - describes both requests in the approvals inbox.
    /// Runs inside the engine's unit of work: it never saves.
    /// </summary>
    public class AttendanceWorkflow : IWorkflowDecisionHandler, IWorkflowRequestDetailsProvider
    {
        private readonly AppDbContext _db;

        public AttendanceWorkflow(AppDbContext db)
        {
            _db = db;
        }

        public bool Handles(string targetEntity) =>
            targetEntity == WorkFlowTypeName.AttendanceCorrections || targetEntity == WorkFlowTypeName.OvertimeRequests;

        // ------------------------------------------------------------------ decisions

        public async Task OnDecisionAsync(string targetEntity, int entityId, RequestStatus status, int? actionByUserId)
        {
            if (status != RequestStatus.Approved) return;

            if (targetEntity == WorkFlowTypeName.OvertimeRequests)
            {
                var o = await _db.OvertimeRequests.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == entityId);
                if (o != null) o.ApprovedMinutes ??= o.PlannedMinutes;
                return;
            }

            var c = await _db.AttendanceCorrections.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == entityId);
            if (c == null || c.AppliedAttendanceId.HasValue) return;

            var day = c.AttendanceDate.Date;
            var next = day.AddDays(1);

            AttendanceModel? record = null;
            if (c.AttendanceId.HasValue)
                record = await _db.Attendances!.IgnoreQueryFilters().FirstOrDefaultAsync(a => a.Id == c.AttendanceId && a.TenantId == c.TenantId);
            record ??= await _db.Attendances!.IgnoreQueryFilters()
                .Where(a => a.TenantId == c.TenantId && a.EmployeeId == c.UserId && a.CheckInTime >= day && a.CheckInTime < next)
                .OrderBy(a => a.CheckOutTime == null ? 0 : 1).ThenBy(a => a.CheckInTime)
                .FirstOrDefaultAsync();

            var checkOut = c.CheckOut.HasValue ? (c.CheckOutNextDay ? next : day).Add(c.CheckOut.Value) : (DateTime?)null;

            if (record == null)
            {
                if (!c.CheckIn.HasValue) return; // validated on create; nothing sensible to write
                var checkIn = day.Add(c.CheckIn.Value);
                var scheduleId = await _db.Schedules!.IgnoreQueryFilters()
                    .Where(s => s.TenantId == c.TenantId && s.EmployeeId == c.UserId && s.Status == ScheduleStatus.Active
                                && s.FromDate < next && s.ToDate >= day)
                    .OrderByDescending(s => s.FromDate)
                    .Select(s => (int?)s.Id)
                    .FirstOrDefaultAsync();

                record = new AttendanceModel
                {
                    TenantId = c.TenantId,
                    EmployeeId = c.UserId,
                    ScheduleId = scheduleId,
                    CheckInTime = checkIn,
                    CheckOutTime = checkOut,
                    Status = checkOut.HasValue ? AttendanceStatus.CheckedOut : AttendanceStatus.CheckedIn,
                    ApprovedBy = actionByUserId,
                    ApprovedOn = DateTime.UtcNow,
                    CreatedBy = actionByUserId ?? c.UserId,
                    UpdatedBy = actionByUserId ?? c.UserId,
                    // the day the punch belongs to, not the day of the approval
                    CreatedAt = checkIn.ToUniversalTime(),
                };
                _db.Attendances!.Add(record);
                _db.KeepCreatedAt(record);
                c.AppliedAttendance = record;
                return;
            }

            if (c.CheckIn.HasValue) record.CheckInTime = day.Add(c.CheckIn.Value);
            if (checkOut.HasValue)
            {
                record.CheckOutTime = checkOut;
                record.Status = AttendanceStatus.CheckedOut;
            }
            record.ApprovedBy = actionByUserId;
            record.ApprovedOn = DateTime.UtcNow;
            if (actionByUserId.HasValue) record.UpdatedBy = actionByUserId.Value;
            c.AppliedAttendanceId = record.Id;
        }

        // ------------------------------------------------------------------ inbox details

        public async Task<RequestDataDTO?> GetDetailsAsync(string targetEntity, int entityId)
        {
            if (targetEntity == WorkFlowTypeName.OvertimeRequests)
            {
                var o = await _db.OvertimeRequests.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == entityId);
                if (o == null) return null;
                var name = await UserName(o.UserId);
                var kind = o.Kind == Access.Models.Attendance.OvertimeKind.OnCall ? "On-call" : "Overtime";
                var lines = new List<string>
                {
                    $"Type {kind}",
                    $"Date {o.WorkDate:yyyy-MM-dd}",
                    $"From {TimeRequestHelpers.Hm(o.FromTime)} to {TimeRequestHelpers.Hm(o.ToTime)}{(o.EndsNextDay ? " (next day)" : "")}",
                    $"Duration {TimeRequestHelpers.Duration(o.ApprovedMinutes ?? o.PlannedMinutes)}",
                };
                if (o.WorkDate.Date <= DateTime.Now.Date)
                {
                    var outside = await new WorkCalendar(_db).WorkedOutsideScheduleAsync(o.UserId, o.WorkDate);
                    lines.Add($"Punched outside the schedule {TimeRequestHelpers.Duration(outside)}");
                }
                lines.Add($"Reason {o.Reason}");
                return new RequestDataDTO
                {
                    Status = o.Status.ToString(),
                    TransDate = o.CreatedAt,
                    RequestType = kind + " request",
                    Title = $"{kind} {o.WorkDate:yyyy-MM-dd} ({TimeRequestHelpers.Duration(o.PlannedMinutes)})",
                    UserName = name,
                    RequestInfo = string.Join(Environment.NewLine, lines),
                };
            }

            var c = await _db.AttendanceCorrections.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(x => x.Id == entityId);
            if (c == null) return null;
            var info = new List<string>
            {
                $"Date {c.AttendanceDate:yyyy-MM-dd}",
                $"Recorded in {c.OriginalCheckIn?.ToString("HH:mm") ?? "-"} / out {c.OriginalCheckOut?.ToString("HH:mm") ?? "-"}",
                $"Requested in {(c.CheckIn.HasValue ? TimeRequestHelpers.Hm(c.CheckIn) : "-")} / out {(c.CheckOut.HasValue ? TimeRequestHelpers.Hm(c.CheckOut) + (c.CheckOutNextDay ? " (next day)" : "") : "-")}",
                $"Reason {c.Reason}",
            };
            return new RequestDataDTO
            {
                Status = c.Status.ToString(),
                TransDate = c.CreatedAt,
                RequestType = "Attendance correction",
                Title = $"Attendance correction {c.AttendanceDate:yyyy-MM-dd}",
                UserName = await UserName(c.UserId),
                RequestInfo = string.Join(Environment.NewLine, info),
            };
        }

        private async Task<string> UserName(int userId) =>
            (await _db.Users.IgnoreQueryFilters().AsNoTracking().Where(u => u.Id == userId)
                .Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync() ?? "").Trim();
    }
}
