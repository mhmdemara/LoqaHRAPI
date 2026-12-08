using LoqaHR.Access.Enum;
using LoqaHR.Dtos.Leave;

namespace LoqaHR.Dtos.Clearance
{
    public class ClearanceDto
    {
        public int Id { get; set; }
        public string TransDate { get; set; }

        public string Notes { get; set; }

        public string CodeId { get; set; }
        public string WorkflowState { get; set; }

        public string? EOSTransCodeId { get; set; } = "";

        public string CreatedOn { get; set; }

        public string ApprovedOn { get; set; }

        public string ApprovedBy { get; set; }

        public int EmployeeID { get; set; }


        public string? WorkerCodeID { get; set; }


        public string? WorkerName { get; set; }

    }
    public class FirstClearanceDto :ClearanceDto
    {
    public List<StepsDto?> Steps { get; set; }
}
    public class CreateClearanceRequest
    {
        public string TransDate { get; set; }

        public string Notes { get; set; }

        //public string CodeId { get; set; }

        //public MZYExitVisaType ExitVisaType { get; set; }

        public string? EOSTransCodeId { get; set; } = "EOS";

        public int? UserId { get; set; } = 0;
    }
    public class UpdateClearanceRequest : CreateClearanceRequest
    {
        public int Id { get; set; }
    }
}
