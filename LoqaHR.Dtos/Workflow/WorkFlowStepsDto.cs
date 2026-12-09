using LoqaHR.Access.Models.WorkFlow;

namespace LoqaHR.Dtos.Workflow
{
    public class WorkFlowStepsDto
    {
        public int StepOrder { get; set; }
        public bool IsFinalStep { get; set; } // for last step in the workflow
        public string? Role { get; set; }         // e.g. "HR"
        public int? SpecificUserId { get; set; }         // e.g. "Manager"
        public int? ManagerLevel { get; set; } // e.g. "1" for direct manager, "2" for next level manager, etc. Max 3 (Configuration)
        public string? Condition { get; set; }    // optional

        /// <summary>Hours to act (1..720); null = the company setting Workflow.DefaultSlaHours.</summary>
        public int? SlaHours { get; set; }

        /// <summary>When the time is up, move the request to the approver's manager.</summary>
        public bool EscalateToManager { get; set; }
    }
}