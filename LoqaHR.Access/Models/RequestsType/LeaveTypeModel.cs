using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.WorkerRequestsModel;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models.RequestsType
{
    public class LeaveTypeModel : BaseModel
    {
        [Required(ErrorMessage = "Leave Type Name is required")]
        [MaxLength(60, ErrorMessage = "Name can't be longer than 60 characters")]
        public string Name { get; set; }

        [DisplayName("Is Image Required")]
        public bool IsImgRequired { get; set; }

        [DisplayName("Working Days Only")]
        public bool WorkingDaysOnly { get; set; }

        public bool DependsOnWorkingDays { get; set; }

        //[DisplayName("Working Days Only")]
        // public bool NeedScdule { get; set; }

        [Display(Name = "Every Year")]
        public int PayEvery { get; set; }

        [Display(Name = "Days")]
        public int Days { get; set; }

        [Display(Name = "Gender")]
        public UserGenderAll? Gender { get; set; } = UserGenderAll.All;

        [Display(Name = "Take Vacation After")]
        public int TakeAfter { get; set; }

        [StringLength(60)]
        public string? ERPCode { get; set; } = "";

        public ICollection<LeaveRequestModel>? LeaveRequest { get; set; }
    }
}
