using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.WorkFlow;

/// <summary>
/// NEW: approver (Delegator) lets another user (Delegate) approve / reject on his behalf for a period.
/// Both of them can act while the delegation is active.
/// </summary>
public class WorkflowDelegation : BaseModel
{
	public int DelegatorUserId { get; set; }

	[ForeignKey("DelegatorUserId")]
	public virtual AppUser? Delegator { get; set; }

	public int DelegateUserId { get; set; }

	[ForeignKey("DelegateUserId")]
	public virtual AppUser? Delegate { get; set; }

	/// <summary>First day (inclusive).</summary>
	public DateTime FromDate { get; set; }

	/// <summary>Last day (inclusive).</summary>
	public DateTime ToDate { get; set; }

	/// <summary>Limit to one request type (WorkflowType.TargetEntity, e.g. "LeaveRequests"). Null = all requests.</summary>
	[StringLength(100)]
	public string? TargetEntity { get; set; }

	/// <summary>Also delegate steps assigned to a role the delegator has (e.g. "hr").</summary>
	public bool IncludeRoleTasks { get; set; }

	[StringLength(500)]
	public string? Reason { get; set; }

	/// <summary>False when revoked.</summary>
	public bool IsActive { get; set; } = true;

	public DateTime? RevokedAt { get; set; }

	public int? RevokedBy { get; set; }
}
