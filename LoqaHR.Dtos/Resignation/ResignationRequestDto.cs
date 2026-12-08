using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.Training;

namespace LoqaHR.Dtos.Resignation
{
    public class ResignationRequestDto
    {
        public int Id { get; set; }

        public string LastWorkingDate { get; set; }
        public string ResignationType { get; set; }

        public int WorkingDays { get; set; }
        public int WorkingMonths { get; set; }
        public int WorkingYears { get; set; }
        public string Comments { get; set; }

        public string Status { get; set; }

        public string CreatedOn { get; set; }

        public string ApprovedOn { get; set; }

        public string ApprovedBy { get; set; }

        public string? WorkerName { get; set; }

        public string? WorkerCodeID { get; set; }
    }

    public class FirstResignationRequestDto : ResignationRequestDto
    {
        public List<StepsDto?> Steps { get; set; }
    }

    public class CreateResignationRequest
    {
        public string LastWorkingDate { get; set; }

        public int ResignationTypeID { get; set; }

        public string Comments { get; set; }

        public int? UserId { get; set; } = 0;
    }
    public class UpdateResignationRequest : CreateResignationRequest
    {
        public int Id { get; set; }
    }
}
