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
    public class TrainingRequestModel : BaseModel
    {
        [Display(Name = "Transaction Date")]
        public DateTime TransDate { get; set; }


        [StringLength(50)]
        public string? TrainerName { get; set; }

        [StringLength(50)]
        public string? CourseName { get; set; }


        [ForeignKey(nameof(PermissionTypeModel))]
        public int TrainingTypeID { get; set; }
        [Display(Name = "Training Type")]
        public TrainingTypeModel TrainingType { get; set; }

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
    }
}
