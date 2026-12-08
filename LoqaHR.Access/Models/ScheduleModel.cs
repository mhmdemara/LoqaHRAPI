using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models
{

    /* public class ScheduleModelOld : BaseModel
     {
         [Required, MaxLength(100)]
         public string Title { get; set; }
         [StringLength(120)]
         public string Description { get; set; }

         public bool MultiAttend { get; set; } = false;
         public bool IsAutoCheckOutEnabled { get; set; } = false;

         public int? CreatedBy { get; set; }

         public ScheduleStatus Status { get; set; }

         public bool Sunday { get; set; }

         public bool Monday { get; set; }

         public bool Tuesday { get; set; }

         public bool Wednesday { get; set; }

         public bool Thursday { get; set; }

         public bool Friday { get; set; }

         public bool Saturday { get; set; }

         public List<AppUser>? Users { get; set; }

         public List<ScheduleLinesModelOld>? ScheduleLines { get; set; }

         public DateTime StartTime
         {
             get
             {
                 DateTime _startTime = DateTime.MinValue;
                 if (ScheduleLines != null && ScheduleLines.Count > 0)
                     _startTime = (DateTime)ScheduleLines.FirstOrDefault()?.StartTime;
                 return _startTime;
             }
         }

         public DateTime EndTime
         {
             get
             {
                 DateTime _endTime = DateTime.MinValue;
                 if (ScheduleLines != null && ScheduleLines.Count > 0)
                     _endTime = (DateTime)ScheduleLines.FirstOrDefault()?.EndTime;
                 return _endTime;
             }
         }

     }

     public class ScheduleLinesModelOld : BaseModel
     {
         public int ScheduleId { get; set; }

         public DayOfWeek DayOfWeekID { get; set; }
         public DateTime StartTime { get; set; }

         public DateTime EndTime { get; set; }

         public DateTime? AutoCheckOutTime { get; set; }

         public TimeOnly? TestTimeOnly { get; set; }

         public TimeSpan? TestTimeSpan { get; set; }

         [ForeignKey("ScheduleId")]
         public ScheduleModel Schedule { get; set; }
     }
     */

    public class ScheduleModel : BaseModel
    {
        [Required, MaxLength(100)]
        public string Title { get; set; }

        public string Description { get; set; }
        public bool IsAutoCheckOutEnabled { get; set; } = false;

        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }

        //public bool IsOvernight { get; set; }// => ShiftEnd.Date > ShiftStart.Date;

        public int EmployeeId { get; set; }

        public bool? IsNightShift { get; set; } = false;
        public ScheduleStatus Status { get; set; }

        /// <summary>Set on the week schedules generated from a shift rotation (they are replaced when it changes).</summary>
        public int? ShiftAssignmentId { get; set; }

        [ForeignKey("EmployeeId")]
        public virtual AppUser? Employee { get; set; }

        public List<ScheduleLinesModel>? ScheduleLines { get; set; }

        public bool MultiAttend
        {
            get
            {
                DayOfWeek dayOfWeek = DateTime.UtcNow.AddHours(3).DayOfWeek;

                bool _MultiAttend = false;
                if (ScheduleLines != null && ScheduleLines.Count > 1)
                {
                    int MultiLineToday = ScheduleLines.Where(s => s.DayOfWeekID == dayOfWeek).Count();
                    if (MultiLineToday > 1)
                        _MultiAttend = true;
                }
                return _MultiAttend;
            }
        }
        public string WorkerName
        {
            get
            {

                if (Employee != null)
                    return Employee.EmplyeeName;
                return "";
            }
        }
        public TimeSpan StartTime
        {
            get
            {
                TimeSpan _startTime = TimeSpan.FromTicks(DateTime.MinValue.Ticks);

                if (FirstLine != null)
                {
                    _startTime = (TimeSpan)FirstLine.StartTime;
                }
                return _startTime;
            }
        }
        public ScheduleLinesModel FirstLine
        {
            get
            {
                if (ScheduleLines != null && ScheduleLines.Count > 0)
                {
                    ScheduleLinesModel newLine = new ScheduleLinesModel();

                    newLine = ScheduleLines?.FirstOrDefault(l => l.DayOfWeekID == DateTime.UtcNow.AddHours(3).DayOfWeek);
                    if (newLine == null)
                        newLine = ScheduleLines.FirstOrDefault();
                    return newLine;
                }
                return null;
            }
        }
        public TimeSpan EndTime
        {
            get
            {
                TimeSpan _endTime = TimeSpan.FromTicks(DateTime.MaxValue.Ticks);
                if (FirstLine != null)
                    _endTime = FirstLine.EndTime;
                return _endTime;
            }
        }
    }

    public class ScheduleLinesModel : BaseModel
    {
        public int ScheduleId { get; set; }

        public bool IsOffDay { get; set; } = false;

        public bool IsVirtualOffDay { get; set; } = false;
        public DayOfWeek DayOfWeekID { get; set; }
        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public int GraceMinutes { get; set; }

        /// <summary>Flexible start: may start up to this many minutes after StartTime, then must work the line's length. 0 = fixed.</summary>
        public int FlexMinutes { get; set; }

        public TimeSpan? AutoCheckOutTime { get; set; }

        /// <summary>Shift template the line came from (lines generated from a rotation).</summary>
        public int? ShiftTemplateId { get; set; }

        [ForeignKey("ScheduleId")]
        public virtual ScheduleModel Schedule { get; set; }

        //public bool IsNightShift => EndTime < StartTime;

        //public TimeSpan StartTimeKSA => StartTime.Hours.ad;
    }
}
