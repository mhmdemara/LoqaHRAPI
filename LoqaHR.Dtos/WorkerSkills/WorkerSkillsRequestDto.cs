using LoqaHR.Access.Models.HRModels;

namespace LoqaHR.Dtos.WorkerSkills
{
    public class WorkerSkillsRequestDto
    {
        public int Id { get; set; }
        public string RatingLevelDate { get; set; }
        public string Certifier { get; set; } //worker
        public int Experience { get; set; }
        public bool IsCertified { get; set; }
        public string Person { get; set; }//worker
        public string RatingLevel { get; set; }
        public string RatingLevelExaminer { get; set; }
        public string RatingLevelType { get; set; }
        public string Skill { get; set; }
        public string CreatedOn { get; set; }
        public string CreatedBy { get; set; }
        public string ApprovedBy { get; set; }
        public string ApprovedOn { get; set; }
    }
    public class CreateWorkerSkillsRequest
    {
        public string RatingLevelDate { get; set; }
        public int UserId { get; set; }
        public int CertifierId { get; set; }
        public int RatingLevelExaminerID { get; set; }
        public int RatingLevelId { get; set; }
        public int SkillID { get; set; }
        public HRMSkillLevelType RatingLevelType { get; set; }
        public int Experience { get; set; }
        public bool IsCertified { get; set; }
    }
    public class UpdateWorkerSkillsRequest : CreateWorkerSkillsRequest
    {
        public int ID { get; set; }
    }

}
