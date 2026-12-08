using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models.Attendance
{
    public enum OvertimeKind
    {
        /// <summary>Extra hours before / after the shift or on an off day.</summary>
        Overtime,
        /// <summary>On-call: available outside working hours (called in or on standby).</summary>
        OnCall,
    }

    /// <summary>
    /// Overtime / on-call request for one day and time range. Goes through the workflow (entity "OvertimeRequests").
    /// Approved minutes feed the monthly timesheet and, later, the payroll export.
    /// </summary>
    public class OvertimeRequestModel : BaseModel
    {
        public int UserId { get; set; }

        public OvertimeKind Kind { get; set; } = OvertimeKind.Overtime;

        /// <summary>Day the work starts (date only).</summary>
        public DateTime WorkDate { get; set; }

        public TimeSpan FromTime { get; set; }
        public TimeSpan ToTime { get; set; }

        /// <summary>ToTime is on the next day.</summary>
        public bool EndsNextDay { get; set; }

        /// <summary>Requested minutes (ToTime - FromTime).</summary>
        public int PlannedMinutes { get; set; }

        /// <summary>Minutes counted after approval (= planned for now).</summary>
        public int? ApprovedMinutes { get; set; }

        [StringLength(300)]
        public string? Reason { get; set; }

        public RequestStatus Status { get; set; } = RequestStatus.Pending;
        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedOn { get; set; }
    }
}
