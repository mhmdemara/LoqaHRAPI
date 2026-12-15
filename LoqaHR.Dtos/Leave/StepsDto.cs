using System;
using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.Leave;

public class StepsDto
{
    public int Id { get; set; }
    public int? AssignedToUserId { get; set; }
    public string AssignedToUserName { get; set; }
    public int RequesterUserId { get; set; }
    public string RequesterUserName { get; set; }
    public string? Comment { get; set; }
    public WorkflowState Status { get; set; }
    public DateTime? ActionDate { get; set; }


    // ----------------------------- NEW (optional, ignored by old clients) -----------------------------

    public int? StepOrder { get; set; }

    /// <summary>Who actually approved / rejected.</summary>
    public string? ActionByUserName { get; set; }

    /// <summary>Original approver when the action was done by a delegate.</summary>
    public string? OnBehalfOfUserName { get; set; }

    /// <summary>Approver the step was taken from (HR reassignment or time-limit escalation).</summary>
    public string? ReassignedFromUserName { get; set; }

    /// <summary>Not reached yet: the approver the workflow is expected to ask next (may change if the data or the managers change).</summary>
    public bool IsExpected { get; set; }

    /// <summary>How the expected approver was found: Manager1..3, Role, User.</summary>
    public string? ApproverKind { get; set; }
}

/// <summary>All approval steps of a request: done, waiting and expected.</summary>
public class RequestStepsDto
{
    public string TargetEntity { get; set; } = string.Empty;
    public int EntityId { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<StepsDto?> Steps { get; set; } = new();
}
