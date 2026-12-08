using LoqaHR.Access.Enum;
using LoqaHR.Dtos.Leave;

namespace LoqaHR.Dtos.ExitVisa
{
    public class ExitVisaDto
    {
        public int Id { get; set; }
        public string FromDate { get; set; }
        public string ToDate { get; set; }

        public string Notes { get; set; }

        public string VacationCodeId { get; set; } = "";

        public string CodeId { get; set; }

        public string ExitVisaType { get; set; }

        public bool ForPublicHolidy { get; set; } = false;
        public string WorkflowState { get; set; }

        public string? EOSTransCodeId { get; set; } = "";

        public string CreatedOn { get; set; }

        public string ApprovedOn { get; set; }

        public string ApprovedBy { get; set; }


        public string? WorkerName { get; set; }

        public string? WorkerCodeID { get; set; }

    }

    public class FirstExitVisaDto : ExitVisaDto
    {
        public List<StepsDto?> Steps { get; set; }
    }
    public class CreateExitVisaRequest
    {
        public string FromDate { get; set; }
        public string ToDate { get; set; }

        public string? Notes { get; set; } = "";

        public string? VacationCodeId { get; set; } = "";

        //public string? CodeId { get; set; } = "";

        public MZYExitVisaType ExitVisaType { get; set; }

        public bool ForPublicHolidy { get; set; } = false;
        //public WorkflowState WorkflowState { get; set; }

        public string? EOSTransCodeId { get; set; } = "";

        public int? UserId { get; set; } = 0;
    }
    public class UpdateExitVisaRequest : CreateExitVisaRequest
    {
        public int Id { get; set; }
    }
}
