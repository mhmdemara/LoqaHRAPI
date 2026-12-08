namespace LoqaHR.Dtos.Dtos.Workflow
{
    public class WorkflowStepDto
    {
        public int Id { get; set; }
        public int WorkflowTypeId { get; set; }
        public int StepOrder { get; set; }
        public bool IsFinalStep { get; set; }
        public string? Role { get; set; }         // e.g. "HR"
        public int? SpecificUserId { get; set; }         // e.g. "specific user"
        public int? ManagerLevel { get; set; } // e.g. "1" for direct manager, "2" for next level manager, etc. Max 3 (Configuration)
        public string? Condition { get; set; }    // optional
    }
}
