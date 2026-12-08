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
    public class PermissionRequestModel : BaseModel
    {


        [Display(Name = "Transaction Date")]
        public DateTime TransDate { get; set; }
        [Display(Name = "From Date")]
        public TimeSpan FromTime { get; set; }


        [Display(Name = "To Date")]
        public TimeSpan ToTime { get; set; }

        [ForeignKey(nameof(PermissionTypeModel))]

        public int PermissionTypeID { get; set; }
        [Display(Name = "Permission Type")]
        public PermissionTypeModel PermissionType { get; set; }

        [StringLength(500)]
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

        public TimeSpan Duration
        {
            get
            {
                TimeSpan Duration = ToTime - FromTime;
                return Duration;
            }
        }
    }
}
