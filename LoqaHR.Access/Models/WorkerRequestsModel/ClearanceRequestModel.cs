using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.WorkerRequestsModel
{
    public class ClearanceRequestModel : BaseModel
    {
        [Display(Name = "Trans Date")]
        public DateTime TransDate { get; set; }
        [Display(Name = "Notes"),StringLength(120)]
        public string Notes { get; set; }

        [StringLength(20), Display(Name = "Code Id")]
        public string? CodeId { get; set; } = "";
        public WorkflowState WorkflowState { get; set; }
        [StringLength(20), Display(Name = "EOS Code Id")]
        public string EOSTransCodeId { get; set; } = "";

        public bool? IsIntegrated { get; set; } = false;

        [ForeignKey(nameof(User))]
        [Display(Name = "Requested By")]
        public int UserId { get; set; }
        public AppUser User { get; set; }

        [Display(Name = "Approved By")]
        public int? ApprovedBy { get; set; }

        [Display(Name = "Approved On")]
        public DateTime? ApprovedOn { get; set; }
    }
}
