namespace LoqaHR.Dtos.WorkerExperience
{
    public class HRMWorkerExperienceDto
    {
        public int Id { get; set; }
        public bool AllowContactEmployer { get; set; }
        public string? StartDate { get; set; }
        public string? URL { get; set; }
        public string? Note { get; set; }
        public string? EmployerLocation { get; set; }
        public string? Phone { get; set; }
        public string? EndDate { get; set; }
        public string? EmployerName { get; set; }
        public string? EmployerPosition { get; set; }
        public string? WorkerName { get; set; }
        public string? CreatedOn { get; set; }
    }

    public class CreateWorkerExperienceRequest
    {
        public bool AllowContactEmployer { get; set; }
        public string? StartDate { get; set; }
        public string? URL { get; set; }
        public string? Note { get; set; }
        public string? EmployerLocation { get; set; }
        public string? Phone { get; set; }
        public string? EndDate { get; set; }
        public string? EmployerName { get; set; }
        public string? EmployerPosition { get; set; }
    }

    public class UpdateWorkerExperienceRequest : CreateWorkerExperienceRequest
    {
        public int Id { get; set; }
    }
}
