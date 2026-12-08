using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.BankInstallation
{
    public class BankInstallationDto
    {
        public int Id { get; set; }
        public string RequestDate {  get; set; }

        public string BankName { get; set; }
        public string Notes { get; set; }
        public string WorkflowState { get; set; }

        public bool IsCompleted { get; set; } = false;

        public bool IsApproved { get; set; } = false;
        public string CreatedOn { get; set; }

        public string ApprovedOn { get; set; }

        public string ApprovedBy { get; set; }


        public string? WorkerName { get; set; }

        public string? WorkerCodeID { get; set; }

    }

    public class CreateBankInstallationRequest
    {
        public string RequestDate { get; set; }

        public string Notes { get; set; }
        public int BankId { get; set; }
    }

    public class UpdateBankInstallationRequest : CreateBankInstallationRequest
    {
        public int Id { get; set; }
    }

}
