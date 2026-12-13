using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Chat;
using LoqaHR.Access.Models.RequestsType;
using LoqaHR.Access.Models.WorkerRequestsModel;
using LoqaHR.Access.Tenant.Models;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Identity
{
    public class AppUser : IdentityUser<int>
    {
        [MaxLength(50)]
        public string FirstName { get; set; }

        [MaxLength(50)]
        public string LastName { get; set; }

        [MaxLength(100)]
        public string? Designation { get; set; }

        [MaxLength(120)]
        public string? JobName { get; set; }


        [MaxLength(20)]
        public override string? PhoneNumber { get; set; }

        public UserGender Gender { get; set; }

        //[ForeignKey(nameof(Schedule))]
        //public int? ScheduleId { get; set; }
        //public ScheduleModel? Schedule { get; set; }

        public int? ParentId { get; set; }

        public UserStatus Status { get; set; } = UserStatus.Active;

        [MaxLength(100)]
        public string? UniqueId { get; set; }

        //[MaxLength(20)]
        //public string? WorkerCodeId { get; set; }

        [MaxLength(250)]
        public string? ImgUrl { get; set; }

        [MaxLength(200)]
        public string? Address { get; set; }

        [MaxLength(10)]
        public string? PrimaryColor { get; set; } = "#E5E5E5";

        [MaxLength(10)]
        public string? SecondaryColor { get; set; } = "#3E2D95";

        [MaxLength(15)]
        public string? AlternatePhoneNumber { get; set; }

        [MaxLength(120)]
        public string? TempPassword { get; set; }
       // public DateTime? Dob { get; set; }

        public DateTime? DateOfJoining { get; set; }
        public DateTime? DateOfBirth { get; set; }

        /// <summary>Nationality: ISO 3166 alpha-2 code (SA, EG…) or the text given at hiring. Used by the Nitaqat report.</summary>
        [MaxLength(60)]
        public string? Nationality { get; set; }

        /// <summary>Person with a disability registered with the authorities (counts more in Nitaqat).</summary>
        public bool IsDisabled { get; set; }

        

        [MaxLength(120)]
        public string? DepartmentCode { get; set; } = "";

        [MaxLength(120)]
        public string? BusinessUnitCode { get; set; } = "";

        public DateTime? SuspendedDate { get; set; } = DateTime.MaxValue;

        [Column(TypeName = "decimal(10, 2)")]
        public decimal? BaseSalary { get; set; } = 0;

        public int? CreatedBy { get; set; }


        public bool? ReceiveAttendanceNotification { get; set; } = true;
        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(10, 2)")]
        public decimal? PrimarySalesTarget { get; set; }


        [Column(TypeName = "decimal(10, 2)")]
        public decimal? SecondarySalesTarget { get; set; }

        public int AvailableLeaveCount { get; set; } = 0;

        [ForeignKey(nameof(Team))]
        public int? TeamId { get; set; }
        public TeamModel? Team { get; set; }

        [ForeignKey(nameof(Tenant))]
        public int? TenantId { get; set; }

        [Display(Name = "Leave Type")]
        public int? LeaveTypeId { get; set; }

        [ForeignKey("LeaveTypeId")]
        public LeaveTypeModel? LeaveType { get; set; }

        [ForeignKey("ParentId")]
        public AppUser? Parent { get; set; }

        public TenantModel? Tenant { get; set; }

        public ICollection<AttendanceModel>? Attendances { get; set; }
        public ICollection<ResetPasswordModel>? ResetPasswords { get; set; }
        public List<ChatModel>? Chats { get; set; }
        public List<ExpenseRequestModel>? ExpenseRequests { get; set; }
        public List<LeaveRequestModel>? LeaveRequests { get; set; }
        public UserDeviceModel? UserDevice { get; set; }
        public ChatStatusModel? ChatStatus { get; set; }

        public PushTokenModel? PushToken { get; set; }
        //public ICollection<BranchModel> Branches { get; set; }
        //public ICollection<UserBranchsModel> Branches { get; set; }
        public ICollection<UserBranchsModel> UserBranches { get; set; }
        public ICollection<ScheduleModel> Schedules { get; set; }
        public string EmplyeeName
        {
            get
            {
                return FirstName;
            }
        }
        public string GetFullName()
        {
            return  LastName;
        }
        public int ScheduleId
        {
            get
            {
                int newId = 0;
                if (this.Schedule != null)
                {
                    newId = this.Schedule.Id;
                }
                return newId;
            }
        }

        public ScheduleModel? Schedule
        {
            get
            {
                DateTime currentDate = DateTime.Now;
                if (this.Schedules != null && Schedules.Count > 0)
                {
                    // a dated schedule that covers today wins (a shift-rotation week first, then the latest);
                    // the same rule as WorkCalendar.PickSchedule, so check-in and timesheets agree
                    var _schdule = Schedules
                        .Where(s => s != null && s.ToDate > s.FromDate && s.FromDate.Date <= currentDate.Date && s.ToDate.Date > currentDate.Date)
                        .OrderByDescending(s => s.ShiftAssignmentId != null)
                        .ThenByDescending(s => s.Id)
                        .FirstOrDefault();
                    if (_schdule == null)
                    {
                        // the default schedule (no dates); old behaviour as the last resort
                        _schdule = Schedules.Where(s => s != null && s.ToDate <= s.FromDate).OrderBy(s => s.Id).FirstOrDefault()
                                   ?? Schedules.FirstOrDefault();
                    }
                   return _schdule;
                }
                return null;
            }
        }

    }

}
