using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Attendance;

namespace LoqaHR.Dtos.Attendance
{
    // ================================================================ attendance corrections

    /// <summary>Dates "yyyy-MM-dd", times "HH:mm" (local company time).</summary>
    public class CreateAttendanceCorrection
    {
        /// <summary>HR: the employee; empty = me.</summary>
        public int? UserId { get; set; }
        public string AttendanceDate { get; set; } = "";
        public string? CheckIn { get; set; }
        public string? CheckOut { get; set; }
        public bool CheckOutNextDay { get; set; }
        public string? Reason { get; set; }
    }

    public class UpdateAttendanceCorrection : CreateAttendanceCorrection
    {
        public int Id { get; set; }
    }

    public class AttendanceCorrectionDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public DateTime AttendanceDate { get; set; }
        public string? CheckIn { get; set; }
        public string? CheckOut { get; set; }
        public bool CheckOutNextDay { get; set; }
        public string? OriginalCheckIn { get; set; }
        public string? OriginalCheckOut { get; set; }
        public string? Reason { get; set; }
        public RequestStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ApprovedOn { get; set; }
    }

    // ================================================================ overtime / on-call

    public class CreateOvertimeRequest
    {
        public int? UserId { get; set; }
        public OvertimeKind Kind { get; set; } = OvertimeKind.Overtime;
        public string WorkDate { get; set; } = "";
        public string FromTime { get; set; } = "";
        public string ToTime { get; set; } = "";
        public bool EndsNextDay { get; set; }
        public string? Reason { get; set; }
    }

    public class UpdateOvertimeRequest : CreateOvertimeRequest
    {
        public int Id { get; set; }
    }

    public class OvertimeRequestDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public OvertimeKind Kind { get; set; }
        public DateTime WorkDate { get; set; }
        public string FromTime { get; set; } = "";
        public string ToTime { get; set; } = "";
        public bool EndsNextDay { get; set; }
        public int PlannedMinutes { get; set; }
        public int? ApprovedMinutes { get; set; }
        /// <summary>Minutes worked that day outside the scheduled hours (from the punches), to compare with the request.</summary>
        public int? WorkedOutsideScheduleMinutes { get; set; }
        public string? Duration { get; set; }
        public string? Reason { get; set; }
        public RequestStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ================================================================ timesheets

    public enum TimesheetDayStatus
    {
        Present,
        Absent,
        MissingPunch,
        Leave,
        Holiday,
        OffDay,
        Upcoming,
    }

    public class TimesheetDayDto
    {
        public DateTime Date { get; set; }
        public TimesheetDayStatus Status { get; set; }
        /// <summary>"08:00-16:00" (several shifts joined with ", ").</summary>
        public string? Scheduled { get; set; }
        public int ScheduledMinutes { get; set; }
        public string? FirstIn { get; set; }
        public string? LastOut { get; set; }
        public int WorkedMinutes { get; set; }
        public int LateMinutes { get; set; }
        public int EarlyLeaveMinutes { get; set; }
        public int OvertimeMinutes { get; set; }
        public int OnCallMinutes { get; set; }
        public string? Holiday { get; set; }
        public bool HasPendingCorrection { get; set; }
        public bool HasPendingOvertime { get; set; }
    }

    public class TimesheetSummaryDto
    {
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public string? DepartmentCode { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public int ScheduledDays { get; set; }
        public int PresentDays { get; set; }
        public int AbsentDays { get; set; }
        public int MissingPunchDays { get; set; }
        public int LeaveDays { get; set; }
        public int WorkedMinutes { get; set; }
        public int ScheduledMinutes { get; set; }
        public int LateMinutes { get; set; }
        public int EarlyLeaveMinutes { get; set; }
        public int OvertimeMinutes { get; set; }
        public int OnCallMinutes { get; set; }
        public int PendingCorrections { get; set; }
        public int PendingOvertime { get; set; }
        /// <summary>Open (no decision yet) / Approved / Rejected.</summary>
        public string PeriodStatus { get; set; } = "Open";
        public DateTime? ApprovedOn { get; set; }
        public string? ApprovedByName { get; set; }
        public string? Comment { get; set; }
    }

    public class TimesheetDetailsDto : TimesheetSummaryDto
    {
        public List<TimesheetDayDto> Days { get; set; } = new();
    }

    public class TimesheetDecisionDto
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public List<int> UserIds { get; set; } = new();
        public string? Comment { get; set; }
    }
}
