using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.WorkerRequestsModel
{
    public class TransferWorkerModel : BaseModel
    {
        [Display(Name = "Business"), StringLength(60)]
        public string? BusinessUnitID { get; set; }

        [Display(Name = "Branch")]
        public int? BranchID { get; set; }

        [Display(Name = "Department"), StringLength(60)]
        public string? DepartmentID { get; set; }


        [Display(Name = "To Business"), StringLength(60)]
        public string? ToBusinessUnitID { get; set; }

        [Display(Name = "To Branch")]
        public int? ToBranchID { get; set; }

        [Display(Name = "To Department"), StringLength(60)]
        public string? ToDepartmentID { get; set; }

        public bool IsApproved { get; set; } = false;

        public RequestStatus WorkflowState { get; set; }

        [ForeignKey(nameof(User))]
        [Display(Name = "Requested By")]
        public int UserId { get; set; }
        public AppUser User { get; set; }

        [Display(Name = "Approved By")]
        public int? ApprovedBy { get; set; }
        [Display(Name = "Approved On")]
        public DateTime? ApprovedOn { get; set; }

        [ForeignKey(nameof(BranchID))]
        public BranchModel FromBranch { get; set; }

        [ForeignKey(nameof(ToBranchID))]
        public BranchModel ToBranch { get; set; }

        [ForeignKey(nameof(DepartmentID))]
        public DimensionModel departmentFrom { get; set; }

        [ForeignKey(nameof(BusinessUnitID))]
        public DimensionModel BusinessUnitFrom { get; set; }


        [ForeignKey(nameof(ToDepartmentID))]
        public DimensionModel departmentTo { get; set; }

        [ForeignKey(nameof(ToBusinessUnitID))]
        public DimensionModel BusinessUnitTo { get; set; }

    }
}
