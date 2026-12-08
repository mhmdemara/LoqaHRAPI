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
    public class VisaExitRequestModel : BaseModel
    {
        [Display(Name = "From Date")]
        public DateTime FromDate { get; set; }

        [Display(Name = "To Date")]
        public DateTime ToDate { get; set; }
        [Display(Name = "Notes")]
        [StringLength(120)]
        public string Notes { get; set; }

        [StringLength(20) , Display(Name = "Vacation Code Id")]
        public string VacationCodeId { get; set; } = "";

        [StringLength(20), Display(Name = "Code Id")]
        public string? CodeId { get; set; } = "";

        public MZYExitVisaType ExitVisaType { get; set; }

        public bool ForPublicHolidy { get; set; } = false;
        public WorkflowState WorkflowState { get; set; }
        [StringLength(20), Display(Name = "EOS Code Id")]
        public string? EOSTransCodeId { get; set; } = "";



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
