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
    public class WorkerBankModel : BaseModel
    {
        [Display(Name = "BankCodeID"),StringLength(4)]
        public string BankCodeID { get; set; }

        [Display(Name = "BankCodeID"), StringLength(60)]
        public string BankName { get; set; }

        [Display(Name = "IBAN"), StringLength(25)]
        public string IBAN { get; set; }

        public bool IsApproved { get; set; } = false;

        public WorkflowState WorkflowState { get; set; }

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
