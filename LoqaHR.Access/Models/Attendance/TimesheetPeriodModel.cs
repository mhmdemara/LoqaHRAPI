using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models.Attendance
{
    /// <summary>
    /// Monthly timesheet of one employee, approved by the manager or HR.
    /// The totals are a snapshot taken at approval; while approved, corrections and overtime for that month are refused.
    /// </summary>
    public class TimesheetPeriodModel : BaseModel
    {
        public int UserId { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }

        /// <summary>Pending (reopened) / Approved / Rejected.</summary>
        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        public int ScheduledDays { get; set; }
        public int PresentDays { get; set; }
        public int AbsentDays { get; set; }
        public int MissingPunchDays { get; set; }
        public int LeaveDays { get; set; }
        public int WorkedMinutes { get; set; }
        public int LateMinutes { get; set; }
        public int EarlyLeaveMinutes { get; set; }
        public int OvertimeMinutes { get; set; }
        public int OnCallMinutes { get; set; }

        [StringLength(300)]
        public string? Comment { get; set; }

        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedOn { get; set; }
    }
}
