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
    public class BankInstallationModel : BaseModel
    {
        [Display(Name = "Request Date")]
        public DateTime RequestDate { get; set; }

        public int BankID { get; set; }


        [Display(Name = "Notes"),StringLength(120)]
        public string Notes { get; set; }

        public bool IsApproved { get; set; } = false;

        public bool? IsIntegrated { get; set; } = false;
        public WorkflowState WorkflowState { get; set; }

        [ForeignKey(nameof(User))]
        [Display(Name = "Requested By")]
        public int UserId { get; set; }
        public AppUser User { get; set; }

        [Display(Name = "Approved By")]
        public int? ApprovedBy { get; set; }
        [Display(Name = "Approved On")]
        public DateTime? ApprovedOn { get; set; }

        [ForeignKey("BankID")]
        public WorkerBankModel WorkerBank { get; set; }
    }
}
