namespace LoqaHR.Dtos.Workflow
{
    /// <summary>HR moves a pending approval step to another approver.</summary>
    public class ReassignStepDto
    {
        public int StepInstanceId { get; set; }
        public int NewAssigneeUserId { get; set; }

        /// <summary>Why (shown in the request's approval steps).</summary>
        public string? Reason { get; set; }
    }

    /// <summary>Several pending steps (e.g. all steps of an employee who left) to one approver.</summary>
    public class ReassignStepsDto
    {
        public List<int> StepInstanceIds { get; set; } = new();
        public int NewAssigneeUserId { get; set; }
        public string? Reason { get; set; }
    }
}
