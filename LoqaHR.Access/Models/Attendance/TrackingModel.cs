using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.Attendance
{
    public class TrackingModel : BaseModel
    {
        //TODO Add fields
        /*
         *double latitude;
         double longitude;
         double altitude;
         double bearing;
         double accuracy;
         double speed;
         double time;
         bool isMock; 
         
         */
        [ForeignKey(nameof(Attendance))]
        public int? AttendanceId { get; set; }

        public AttendanceModel? Attendance { get; set; }

        [Column(TypeName = "decimal(10, 7)")]
        public decimal Latitude { get; set; }

        [Column(TypeName = "decimal(10, 7)")]
        public decimal Longitude { get; set; }

        [MaxLength(700)]
        public string? Address { get; set; }

        public bool IsMock { get; set; } = false;

        public int BatteryPercentage { get; set; } = 0;

        public int? ScheduleId { get; set; }

        public int? ShiftId { get; set; }

        public int? EmployeeId { get; set; } = null;

        public bool IsGPSOn { get; set; } = true;

        public bool IsWifiOn { get; set; } = false;

        [Display(Name = "Shift Start")]
        public TimeSpan ShiftStartTime { get; set; } = new TimeSpan(0);

        

        [Display(Name = "ShiftEnd")]
        public TimeSpan ShiftEndTime { get; set; } = new TimeSpan(24,59,59);



        [MaxLength(5)]
        public int SignalStrength { get; set; } = 1;
        [StringLength(120)]
        public int? Accuracy { get; set; }
        [StringLength(120)]
        public string? Activity { get; set; }
        [StringLength(120)]
        public string? ImageUrl { get; set; }

        public int? BranchID { get; set; }

        [ForeignKey("BranchID")]
        public virtual BranchModel? branch { get; set; }

        [ForeignKey("EmployeeId")]
        public virtual AppUser? Employee { get; set; }

        public TrackingTypeEnum Type { get; set; }

    }


    public enum TrackingTypeEnum
    {
        CheckedIn,
        Travelling,
        Still,
        CheckedOut,
        AutoCheckedOut,
        ProofPost
    }
}
