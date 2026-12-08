using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.Attendance
{
    /// <summary>
    /// A named shift ("Morning 07:00-15:00"). Used by the days of a rotation.
    /// Flexible: the employee may start up to <see cref="FlexMinutes"/> after <see cref="StartTime"/> and must then
    /// complete the shift's length (late = after the flexible window, early leave = shortfall in worked minutes).
    /// </summary>
    public class ShiftTemplateModel : BaseModel
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? Code { get; set; }

        public TimeSpan StartTime { get; set; }

        /// <summary>Before StartTime = ends the next day (night shift).</summary>
        public TimeSpan EndTime { get; set; }

        public int GraceMinutes { get; set; }

        /// <summary>0 = fixed shift.</summary>
        public int FlexMinutes { get; set; }

        public TimeSpan? AutoCheckOutTime { get; set; }

        /// <summary>#RRGGBB, to tell shifts apart in the roster.</summary>
        [MaxLength(9)]
        public string? Color { get; set; }

        public bool IsActive { get; set; } = true;
    }

    /// <summary>
    /// A repeating pattern of <see cref="CycleDays"/> days (e.g. 4 days on, 4 off = 8 days; or 2 weeks morning, 2 weeks night).
    /// Each day of the cycle has a shift or is off.
    /// </summary>
    public class ShiftRotationModel : BaseModel
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Description { get; set; }

        /// <summary>1..56</summary>
        public int CycleDays { get; set; }

        public bool IsActive { get; set; } = true;

        public List<ShiftRotationDayModel> Days { get; set; } = new();
    }

    public class ShiftRotationDayModel : BaseModel
    {
        public int RotationId { get; set; }

        /// <summary>0 .. CycleDays-1</summary>
        public int DayIndex { get; set; }

        /// <summary>null = day off.</summary>
        public int? ShiftTemplateId { get; set; }

        [ForeignKey(nameof(RotationId))]
        public ShiftRotationModel? Rotation { get; set; }

        [ForeignKey(nameof(ShiftTemplateId))]
        public ShiftTemplateModel? ShiftTemplate { get; set; }
    }

    /// <summary>
    /// An employee on a rotation from <see cref="StartDate"/> (day <see cref="StartDayIndex"/> of the cycle) to
    /// <see cref="EndDate"/> (open-ended when null). The rotation is turned into week-long schedules
    /// (ScheduleModel with FromDate / ToDate and ShiftAssignmentId), which check-in, reports and timesheets already use.
    /// </summary>
    public class ShiftAssignmentModel : BaseModel
    {
        public int UserId { get; set; }

        public int RotationId { get; set; }

        public DateTime StartDate { get; set; }

        public DateTime? EndDate { get; set; }

        /// <summary>Which day of the cycle StartDate is (to stagger crews on the same rotation).</summary>
        public int StartDayIndex { get; set; }

        /// <summary>Schedules exist up to this day (exclusive). The daily job extends it.</summary>
        public DateTime? GeneratedUntil { get; set; }

        public bool IsActive { get; set; } = true;

        [ForeignKey(nameof(RotationId))]
        public ShiftRotationModel? Rotation { get; set; }
    }
}
