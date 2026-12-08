using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.WorkerRelatives
{
    public class RelativesRequestDto
    {
        public int Id { get; set; }
        public string ProfessionType { get; set; }
        public string RelativeBirthDate { get; set; }

        public string WorkerRelationType { get; set; }

        public string RelativeName { get; set; } = "";

        public string RelativeNationality { get; set; }

        public string Gender { get; set; }



        public string UpdatedAt { get; set; }
        public string CreatedAt { get; set; }
        public string CreatedOn { get; set; }

        public string ApprovedOn { get; set; }

        public string ApprovedBy { get; set; }

    }

    public class CreateRelativesRequest
    {
        public string ProfessionType { get; set; }
        public string RelativeBirthDate { get; set; }

        public string WorkerRelationType { get; set; }

        public string RelativeName { get; set; } = "";

        public string RelativeNationality { get; set; }

        public GenderMaleFemale Gender { get; set; }
    }
    public class UpdateRelativesRequest : CreateRelativesRequest
    {
        public int Id { get; set; }
    }
}
