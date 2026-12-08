using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.WorkerRequestsModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.WorkFlow;

public class WorkflowStepInstance : BaseModel
{
    public int WorkflowInstanceId { get; set; }
    public WorkflowInstance WorkflowInstance { get; set; }

    public int StepId { get; set; }
    public WorkflowStep Step { get; set; }
    public int RequesterUserId { get; set; }    
    public int? AssignedToUserId { get; set; }
    [MaxLength(50)]
    public string? AssignedRole { get; set; }
    [MaxLength(300)]
    public string? Comment { get; set; }
    public WorkflowState Status { get; set; } = WorkflowState.PendingApproval;
    public DateTime? ActionDate { get; set; }

    [ForeignKey("RequesterUserId")]
    public AppUser RequesterUser { get; set; }

    [ForeignKey("AssignedToUserId")]
    public AppUser? AssignedUser { get; set; }

    // ------------------------------- NEW: audit of who really acted -------------------------------

    /// <summary>User who approved / rejected (may differ from AssignedToUserId: delegate or HR override).</summary>
    public int? ActionByUserId { get; set; }

    /// <summary>Set when the action was done by a delegate: the original approver he acted for.</summary>
    public int? OnBehalfOfUserId { get; set; }

    /// <summary>Delegation used for the action (if any).</summary>
    public int? DelegationId { get; set; }

    // ------------------------------- SLA / escalation -------------------------------
    /// <summary>The approver should act before this time (UTC); null = no limit.</summary>
    public DateTime? DueAt { get; set; }

    /// <summary>Last time the step was escalated (moved to the approver's manager, or flagged).</summary>
    public DateTime? EscalatedAt { get; set; }

    /// <summary>Approver the step was taken from by the last escalation.</summary>
    public int? EscalatedFromUserId { get; set; }

    public int EscalationCount { get; set; }

}


