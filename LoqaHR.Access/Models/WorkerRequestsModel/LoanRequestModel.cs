using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.RequestsType;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.WorkerRequestsModel
{
    public class LoanRequestModel : BaseModel
    {
        [Display(Name = "Transaction Date")]
        public DateTime TransDate { get; set; }

        [Column(TypeName = "decimal(10, 2)")]
        public decimal Amount { get; set; }

        [Column(TypeName = "decimal(10, 2)")]
        public decimal DeductedAmount { get; set; }

        [ForeignKey(nameof(LoanTypeModel))]

        public int LoanTypeId { get; set; }
        [Display(Name = "Loan Type")]
        public LoanTypeModel LoanType { get; set; }


        [ForeignKey(nameof(User))]
        [Display(Name = "Requested By")]
        public int UserId { get; set; }
        public AppUser User { get; set; }

        [Display(Name = "Approved By")]
        public int? ApprovedBy { get; set; }
        [Display(Name = "Approved On")]
        public DateTime? ApprovedOn { get; set; }
        [StringLength(500)]
        public string? Comments { get; set; }

        public RequestStatus Status { get; set; }

        [Column(TypeName = "decimal(10, 2)")]
        public decimal LoanPeriod
        {
            get
            {
                return Amount / DeductedAmount;
            }
        }
    }
}
