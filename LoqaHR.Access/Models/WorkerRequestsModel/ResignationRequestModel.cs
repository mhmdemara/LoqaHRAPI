using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using LoqaHR.Access.Models.RequestsType;

namespace LoqaHR.Access.Models.WorkerRequestsModel
{
    public class ResignationRequestModel : BaseModel
    {


        [Display(Name = "Last Working Date")]
        public DateTime LastWorkingDate { get; set; }

        [ForeignKey(nameof(ResignationTypeModel))]

        public int ResignationTypeID { get; set; }
        [Display(Name = "Resignation Type")]
        public ResignationTypeModel ResignationType { get; set; }
        [StringLength(300)]
        public string? Comments { get; set; }

        [ForeignKey(nameof(User))]
        [Display(Name = "Requested By")]
        public int UserId { get; set; }
        public AppUser User { get; set; }

        [Display(Name = "Approved By")]
        public int? ApprovedBy { get; set; }
        [Display(Name = "Approved On")]
        public DateTime? ApprovedOn { get; set; }
        public RequestStatus Status { get; set; }

        public int WorkingDays
        {
            get
            {
                int days = 0;
                DateTime JoinDate = LastWorkingDate.AddMonths(-1);
                if (User != null && User.DateOfJoining != null)
                    JoinDate = (DateTime)User.DateOfJoining;
                days = LastWorkingDate.Subtract(JoinDate).Days;
                return days;
            }
        }

        public int WorkingMonths
        {
            get
            {
                int days = 0;
                DateTime JoinDate = LastWorkingDate.AddMonths(-1);
                if (User != null && User.DateOfJoining != null)
                    JoinDate = (DateTime)User.DateOfJoining;
                days = LastWorkingDate.Month - JoinDate.Month;
                return days;
            }
        }

        public int WorkingYears
        {
            get
            {
                int days = 0;
                DateTime JoinDate = LastWorkingDate.AddMonths(-1);
                if (User != null && User.DateOfJoining != null)
                    JoinDate = (DateTime)User.DateOfJoining;
                days = LastWorkingDate.Year - JoinDate.Year - 1;
                return days;
            }
        }
    }
}
