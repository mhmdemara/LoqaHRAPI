
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.WorkFlow;

public class WorkflowStep : BaseModel
{
    public int WorkflowTypeId { get; set; }
    public WorkflowType WorkflowType { get; set; }

    public int StepOrder { get; set; }
    public bool IsFinalStep { get; set; }
    public string? Role { get; set; }         // e.g. "HR"
    public int? SpecificUserId { get; set; }         // e.g. "Manager"
    public int? ManagerLevel { get; set; } // e.g. "1" for direct manager, "2" for next level manager, etc. Max 3 (Configuration)
    public string? Condition { get; set; }    // optional
    public int Version { get; set; } // new
    public bool IsActive { get; set; } = true; // new

    /// <summary>Hours the approver has to act (null = the company setting Workflow.DefaultSlaHours, 0 there = no limit).</summary>
    public int? SlaHours { get; set; }

    /// <summary>When the time is up, move the request to the approver's manager (otherwise it is only flagged as overdue).</summary>
    public bool EscalateToManager { get; set; }
}


