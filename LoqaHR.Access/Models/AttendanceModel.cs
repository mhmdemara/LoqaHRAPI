using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.Customers;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models
{
    public class AttendanceModel : BaseModel
    {

        [ForeignKey(nameof(Employee))]
        public int EmployeeId { get; set; }

        public int? ScheduleId { get; set; }

        public int? ShiftId { get; set; }

        public AppUser? Employee { get; set; }

        public DateTime CheckInTime { get; set; }

        public DateTime? CheckOutTime { get; set; }

        public AttendanceStatus Status { get; set; }

        [Display(Name = "Approved By")]
        public int? ApprovedBy { get; set; }

        [Display(Name = "Approved On")]
        public DateTime? ApprovedOn { get; set; }

        public List<TrackingModel>? Trackings { get; set; }

        public List<VisitModel>? Visits { get; set; }

        public TimeSpan WorkingHours
        {
            get
            {
                if (this.CheckOutTime != null && this.CheckInTime != null)
                    return (DateTime)this.CheckOutTime - (DateTime)this.CheckInTime;

                DateTime _today = DateTime.Today;
                if(this.CheckInTime != null && this.CheckInTime.Date == _today.Date)
                    return DateTime.Now - (DateTime)this.CheckInTime;
                return TimeSpan.Zero;
            }
        }

    }

}
