using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.Workflow;

// ===================================== Delegation =====================================

public class WorkflowDelegationDto
{
	public int Id { get; set; }
	public int DelegatorUserId { get; set; }
	public string DelegatorName { get; set; } = string.Empty;
	public int DelegateUserId { get; set; }
	public string DelegateName { get; set; } = string.Empty;
	public DateTime FromDate { get; set; }
	public DateTime ToDate { get; set; }
	public string? TargetEntity { get; set; }
	public string? TargetEntityName { get; set; }
	public bool IncludeRoleTasks { get; set; }
	public string? Reason { get; set; }
	public bool IsActive { get; set; }

	/// <summary>Active | Scheduled | Expired | Revoked</summary>
	public string State { get; set; } = string.Empty;

	public DateTime CreatedAt { get; set; }
	public DateTime? RevokedAt { get; set; }

	/// <summary>Steps approved / rejected through this delegation.</summary>
	public int ActionsCount { get; set; }
}

public class CreateWorkflowDelegationDto
{
	/// <summary>Only HR / admin can set another delegator. Employees: ignored (always the current user).</summary>
	public int? DelegatorUserId { get; set; }

	[Range(1, int.MaxValue)]
	public int DelegateUserId { get; set; }

	public DateTime FromDate { get; set; }

	public DateTime ToDate { get; set; }

	/// <summary>Null / empty = all request types.</summary>
	public string? TargetEntity { get; set; }

	public bool IncludeRoleTasks { get; set; }

	[StringLength(500)]
	public string? Reason { get; set; }
}

public class WorkflowDelegationFilterDto
{
	public int? UserId { get; set; }
	/// <summary>Active | Scheduled | Expired | Revoked</summary>
	public string? State { get; set; }
	public int PageIndex { get; set; } = 1;
	public int PageSize { get; set; } = 25;
}

public class MyDelegationsDto
{
	/// <summary>Delegations I gave to others.</summary>
	public List<WorkflowDelegationDto> Given { get; set; } = new();

	/// <summary>Delegations others gave to me.</summary>
	public List<WorkflowDelegationDto> Received { get; set; } = new();
}

public class WorkflowUserLookupDto
{
	public int Id { get; set; }
	public string Name { get; set; } = string.Empty;
	public string? Code { get; set; }
	public string? JobName { get; set; }
}

// ===================================== Conditions =====================================

public class WorkflowConditionFieldDto
{
	public string Name { get; set; } = string.Empty;
	/// <summary>number | text | date | bool | enum</summary>
	public string Type { get; set; } = "text";
	public List<string>? Options { get; set; }
}

public class WorkflowTargetEntityDto
{
	public string Name { get; set; } = string.Empty;
	public string DisplayName { get; set; } = string.Empty;
}

public class ValidateConditionDto
{
	public string TargetEntity { get; set; } = string.Empty;
	public string? Condition { get; set; }

	/// <summary>Optional: evaluate against an existing request (its Id) to test the result.</summary>
	public int? TestEntityId { get; set; }
}

public class ValidateConditionResultDto
{
	public bool IsValid { get; set; }
	public string? Error { get; set; }
	public List<string> Fields { get; set; } = new();

	/// <summary>Result against TestEntityId (null when not tested).</summary>
	public bool? TestResult { get; set; }

	/// <summary>Field values used in the test.</summary>
	public Dictionary<string, object?>? TestValues { get; set; }
}
