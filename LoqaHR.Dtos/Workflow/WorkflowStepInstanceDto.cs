using LoqaHR.Access.Enum;
using LoqaHR.Dtos.Leave;

namespace LoqaHR.Dtos.Workflow;

public class WorkflowStepInstanceDto
{
    public int Id { get; set; }
    public int StepOrder { get; set; }
    public int? AssignedToUserId { get; set; }
    public int RequesterUserId { get; set; }
    public string AssignedToUserName { get; set; }
    public string RequesterUserName { get; set; }
    public WorkflowState Status { get; set; }
    public string Comment { get; set; }
    public DateTime? ActionDate { get; set; }
    public int WorkflowInstanceId { get; set; }
    public int StepId { get; set; }

    public RequestDataDTO? requestDetails  { get; set; }
    public WorkflowInstanceDto WorkflowInstance { get; set; }

    //----------------------------- NEW -----------------------------
    /// <summary>True when the current user sees this step because of a delegation.</summary>
    public bool IsDelegated { get; set; }

    /// <summary>The current user is the approver named on this waiting step and may forward it to someone else.</summary>
    public bool CanForward { get; set; }

    /// <summary>Name of the original approver when IsDelegated.</summary>
    public string? DelegatedFromUserName { get; set; }

    /// <summary>Who actually approved / rejected (history screens).</summary>
    public string? ActionByUserName { get; set; }

    /// <summary>"approved on behalf of" name (history screens).</summary>
    public string? OnBehalfOfUserName { get; set; }


	// SLA: when the approver should act by (UTC), and escalations
	public DateTime? DueAt { get; set; }
	public bool IsOverdue { get; set; }
	public int EscalationCount { get; set; }
	public string? EscalatedFromUserName { get; set; }
}
public class RequestData
{
    public string Title { get; set; }
    public string UserName { get; set; }
    public string RequestInfo { get; set; }
}

public class RequestDataDTO : RequestData
{
    public DateTime? TransDate { get; set; }

    public string? Attachment { get; set; }
    public string RequestType { get; set; }
    public string Status { get; set; }

    public List<StepsDto?> Steps { get; set; }
}
