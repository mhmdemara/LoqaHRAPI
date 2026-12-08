using LoqaHR.Access.Enum;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.WorkerBank
{
    public class WorkerBankDto
    {
        public int Id { get; set; }
        public string BankCodeID { get; set; }
        public string BankName { get; set; }
        public string IBAN { get; set; }
        public string WorkflowState { get; set; }

        public bool IsApproved { get; set; } = false;
        public string CreatedOn { get; set; }

        public string ApprovedOn { get; set; }

        public string ApprovedBy { get; set; }

    }
    public class CreateBankForUser : CreateWorkerBankRequest
    {
        public int EmployeeId { get; set; }
        public bool IsActive { get; set; } = false;
    }
    public class CreateWorkerBankRequest
    {
        public string BankCodeID { get; set; }
        public string BankName { get; set; }

        public string IBAN { get; set; }
    }
    public class WorkerBankRequesStatus
    {

        public bool IsCompleted { get; set; } = false;

        public bool IsApproved { get; set; } = false;
    }

    public class UpdateWorkerBankRequest : CreateWorkerBankRequest
    {
        public int Id { get; set; }
    }
}
