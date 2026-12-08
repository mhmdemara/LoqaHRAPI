using LoqaHR.Access.Enum;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.Travel;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.WorkerBank
{
    public class TransferWorkerDto
    {
        public int Id { get; set; }

        public string? WorkerName { get; set; }

        public string? WorkerCodeID { get; set; }

        [Display(Name = "Business")]
        public string BusinessUnitID { get; set; }

        [Display(Name = "Branch")]
        public string BranchID { get; set; }

        [Display(Name = "Department")]
        public string DepartmentID { get; set; }


        [Display(Name = "To Business")]
        public string ToBusinessUnitID { get; set; }

        [Display(Name = "To Branch")]
        public string ToBranchID { get; set; }

        [Display(Name = "To Department")]
        public string ToDepartmentID { get; set; }

        public string WorkflowState { get; set; }

        public bool IsApproved { get; set; } = false;
        public string CreatedOn { get; set; }

        public string ApprovedOn { get; set; }

        public string ApprovedBy { get; set; }

    }
    public class FirstTransferWorkerDto : TransferWorkerDto
    {
        public List<StepsDto> Steps { get; set; }
    }
    public class CreateTransferWorkerRequest
    {

        [Display(Name = "Worker Id")]
        public int? WorkerId { get; set; } = null;

        // [Display(Name = "Business")]
        //public string BusinessUnitID { get; set; }

        //[Display(Name = "Branch")]
        // public int BranchID { get; set; }

        // [Display(Name = "Department")]
        // public string DepartmentID { get; set; }


        [Display(Name = "To Business")]
        public string ToBusinessUnitID { get; set; }

        [Display(Name = "To Branch")]
        public int ToBranchID { get; set; }

        [Display(Name = "To Department")]
        public string ToDepartmentID { get; set; }
    }

    public class UpdateTransferWorkerRequest : CreateTransferWorkerRequest
    {
        public int Id { get; set; }
    }
}
