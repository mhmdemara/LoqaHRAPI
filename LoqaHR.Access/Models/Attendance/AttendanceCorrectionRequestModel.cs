using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.Attendance
{
    /// <summary>
    /// "I forgot to punch" / "my punch time is wrong": the employee (or HR for them) asks to set the check-in and/or
    /// check-out of one day. Goes through the workflow (entity "AttendanceCorrections"); on final approval the
    /// attendance record of that day is created or fixed (AttendanceWorkflow).
    /// Times are the company's local wall time, like AttendanceModel.CheckInTime.
    /// </summary>
    public class AttendanceCorrectionRequestModel : BaseModel
    {
        public int UserId { get; set; }

        /// <summary>The day being corrected (date only).</summary>
        public DateTime AttendanceDate { get; set; }

        /// <summary>Requested check-in (null = keep the recorded one).</summary>
        public TimeSpan? CheckIn { get; set; }

        /// <summary>Requested check-out (null = keep the recorded one).</summary>
        public TimeSpan? CheckOut { get; set; }

        /// <summary>The check-out is on the next day (night shift).</summary>
        public bool CheckOutNextDay { get; set; }

        [StringLength(300)]
        public string? Reason { get; set; }

        /// <summary>Attendance record of that day when the request was made (null = no punch at all).</summary>
        public int? AttendanceId { get; set; }

        /// <summary>Recorded times when the request was made, for the approver ("08:05 → 07:58").</summary>
        public DateTime? OriginalCheckIn { get; set; }
        public DateTime? OriginalCheckOut { get; set; }

        public RequestStatus Status { get; set; } = RequestStatus.Pending;
        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedOn { get; set; }

        /// <summary>Attendance record written on approval.</summary>
        public int? AppliedAttendanceId { get; set; }

        [ForeignKey(nameof(AppliedAttendanceId))]
        public AttendanceModel? AppliedAttendance { get; set; }
    }
}
