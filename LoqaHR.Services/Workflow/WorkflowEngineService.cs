using LoqaHR.Services.Settings;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.WorkFlow;
using LoqaHR.Dtos.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Workflow;

/// <summary>
/// Workflow engine (reworked).
///  - Uses only the latest active version of the steps.
///  - Evaluates WorkflowStep.Condition at run time: condition not met -> step Skipped.
///  - No manager at the required level / approver = requester / same approver already approved -> step Skipped.
///  - Approve / reject allowed for: assignee, role member, active delegate, HR/admin override (never the requester).
///  - Every action stores who acted (ActionByUserId) and on behalf of whom (OnBehalfOfUserId, DelegationId).
///  - Final status written to the request through WorkflowEntityRegistry (fixes Training / Relatives / Permission / Bank).
///  - Each operation is saved with ONE SaveChanges (atomic, compatible with EnableRetryOnFailure).
/// </summary>
public class WorkflowEngineService : IWorkflowEngineService
{
	private readonly AppDbContext _db;
	private readonly IPushNotification _push;
	private readonly ILogger<WorkflowEngineService>? _logger;
	private readonly IEnumerable<IWorkflowDecisionHandler> _decisionHandlers;
	private readonly WorkflowEmailNotifier? _emails;
	private readonly ITenantSettings? _settings;

	private const string NotificationTitle = "Workflow Approval";
	private const string FallbackRole = "hr";

	public WorkflowEngineService(AppDbContext db, IPushNotification push, ILogger<WorkflowEngineService>? logger = null,
		IEnumerable<IWorkflowDecisionHandler>? decisionHandlers = null, WorkflowEmailNotifier? emails = null,
		ITenantSettings? settings = null)
	{
		_emails = emails;
		// steps without their own SLA: the company setting Workflow.DefaultSlaHours (0 = no limit)
		_settings = settings;
		_db = db;
		_push = push;
		_logger = logger;
		_decisionHandlers = decisionHandlers ?? Array.Empty<IWorkflowDecisionHandler>();
	}

	// =============================================================== start

	public async Task<ResponseDTO> StartWorkflowAsync(string entityName, int entityId, int requesterUserId, int? managerUserId)
	{
		try
		{
			var workflowType = await _db.WorkflowTypes
				.FirstOrDefaultAsync(w => w.TargetEntity == entityName && w.IsActive);
			// New tenant (no workflow yet): create the default one = direct manager approves.
			// A type that HR deactivated on purpose is NOT recreated.
			workflowType ??= await WorkflowTenantSetup.EnsureTypeAsync(_db, entityName, requesterUserId);
			if (workflowType == null)
				return ResponseDTO.Error("No active workflow found for this entity.");

			var steps = await LoadActiveVersionStepsAsync(workflowType.Id);
			if (steps.Count == 0)
				return ResponseDTO.Error("No active workflow steps found for this workflow type.");

			if (await _db.WorkflowInstances.AnyAsync(i => i.TargetEntity == entityName && i.TargetEntityId == entityId && i.Status == WorkflowState.PendingApproval))
				return ResponseDTO.Error("A workflow is already running for this request.");

			var now = DateTime.UtcNow;
			var instance = new WorkflowInstance
			{
				TenantId = workflowType.TenantId,   // same tenant as its workflow (works without a tenant header too)
				WorkflowTypeId = workflowType.Id,
				TargetEntity = entityName,
				TargetEntityId = entityId,
				WorkflowVersion = steps[0].Version,
				Status = WorkflowState.PendingApproval,
				Steps = new List<WorkflowStepInstance>()
			};
			_db.WorkflowInstances.Add(instance);

			// history line: "submitted by requester" (same as before)
			instance.Steps.Add(new WorkflowStepInstance
			{
				TenantId = instance.TenantId,
				WorkflowInstance = instance,
				StepId = steps[0].Id,
				AssignedToUserId = requesterUserId,
				RequesterUserId = requesterUserId,
				ActionByUserId = requesterUserId,
				Status = WorkflowState.Submitted,
				ActionDate = now
			});

			var ctx = await BuildContextAsync(instance, requesterUserId, managerUserId);
			var pending = await ActivateNextAsync(instance, steps, afterStepOrder: int.MinValue, ctx, lastActorUserId: null);

			await _db.SaveChangesAsync();
			await NotifyAssigneesAsync(pending, instance, ctx);
			if (pending == null) await SafePush(requesterUserId, $"Your {WorkflowEntityRegistry.DisplayName(entityName)} was approved automatically.");

			return ResponseDTO.Succeeded("Done", new WorkflowInstanceDto
			{
				Id = instance.Id,
				Status = instance.Status,
				TargetEntity = instance.TargetEntity,
				TargetEntityId = instance.TargetEntityId
			});
		}
		catch (Exception ex)
		{
			_logger?.LogError(ex, "StartWorkflowAsync {Entity} {Id}", entityName, entityId);
			return ResponseDTO.Error("Error " + ex.Message);
		}
	}

	// =============================================================== approve

	public async Task<ResponseDTO> MoveToNextStepAsync(ApproveRejectDto model, int approvedByUserId)
	{
		try
		{
			var stepInstance = await _db.WorkflowStepInstances
				.Include(s => s.WorkflowInstance)
				.Include(s => s.Step)
				.FirstOrDefaultAsync(s => s.Id == model.StepInstanceId);
			if (stepInstance == null) return ResponseDTO.Error("Step instance not found!!!");
			if (stepInstance.Status != WorkflowState.PendingApproval) return ResponseDTO.Error("Step Already Approved!!");

			var workflow = stepInstance.WorkflowInstance;
			if (workflow.Status != WorkflowState.PendingApproval) return ResponseDTO.Error("This request is no longer pending.");

			var check = await WorkflowAccess.CheckAsync(_db, stepInstance, workflow.TargetEntity, approvedByUserId);
			if (!check.CanAct) return ResponseDTO.Error(check.Reason ?? "You are not authorized to approve this step.");

			var now = DateTime.UtcNow;
			stepInstance.Status = WorkflowState.Approved;
			stepInstance.Comment = Trim300(model.Comment);
			stepInstance.ActionDate = now;
			ApplyActor(stepInstance, approvedByUserId, check);

			var steps = await _db.WorkflowSteps
				.Where(s => s.WorkflowTypeId == workflow.WorkflowTypeId && s.Version == workflow.WorkflowVersion)
				.OrderBy(s => s.StepOrder)
				.ToListAsync();
			var currentStep = steps.FirstOrDefault(s => s.Id == stepInstance.StepId) ?? stepInstance.Step;

			var ctx = await BuildContextAsync(workflow, stepInstance.RequesterUserId, null);
			WorkflowStepInstance? pending = null;
			if (currentStep != null && currentStep.IsFinalStep)
				await CompleteAsync(workflow, ctx, approvedByUserId);
			else
				pending = await ActivateNextAsync(workflow, steps, currentStep?.StepOrder ?? int.MaxValue, ctx, approvedByUserId);

			await _db.SaveChangesAsync();

			await NotifyAssigneesAsync(pending, workflow, ctx);
			if (workflow.Status == WorkflowState.Approved)
				await SafePush(stepInstance.RequesterUserId, $"Your {WorkflowEntityRegistry.DisplayName(workflow.TargetEntity)} was approved.");

			return ResponseDTO.Succeeded("Approved successfully");
		}
		catch (Exception ex)
		{
			_logger?.LogError(ex, "MoveToNextStepAsync {Step}", model.StepInstanceId);
			return ResponseDTO.Error("Error " + ex.Message);
		}
	}

	// =============================================================== reject

	public async Task<ResponseDTO> RejectWorkflow(ApproveRejectDto model, int approvedByUserId)
	{
		try
		{
			var stepInstance = await _db.WorkflowStepInstances
				.Include(s => s.WorkflowInstance)
				.FirstOrDefaultAsync(s => s.Id == model.StepInstanceId);
			if (stepInstance == null) return ResponseDTO.Error("Step not found.");
			if (stepInstance.Status != WorkflowState.PendingApproval) return ResponseDTO.Error("This step has already been completed.");

			var workflow = stepInstance.WorkflowInstance;
			// FIX: role-assigned steps could never be rejected (AssignedToUserId is null for them)
			var check = await WorkflowAccess.CheckAsync(_db, stepInstance, workflow.TargetEntity, approvedByUserId);
			if (!check.CanAct) return ResponseDTO.Error(check.Reason ?? "You are not authorized to reject this step.");

			var now = DateTime.UtcNow;
			stepInstance.Status = WorkflowState.Rejected;
			stepInstance.Comment = Trim300(model.Comment);
			stepInstance.ActionDate = now;
			ApplyActor(stepInstance, approvedByUserId, check);
			workflow.Status = WorkflowState.Rejected;

			await ApplyEntityStatusAsync(workflow, RequestStatus.Rejected, approvedByUserId);
			await _db.SaveChangesAsync();

			await SafePush(stepInstance.RequesterUserId, $"Your {WorkflowEntityRegistry.DisplayName(workflow.TargetEntity)} was rejected.");
			return ResponseDTO.Succeeded("Rejected successfully");
		}
		catch (Exception ex)
		{
			_logger?.LogError(ex, "RejectWorkflow {Step}", model.StepInstanceId);
			return ResponseDTO.Error("Error " + ex.Message);
		}
	}

	public async Task<ResponseDTO> CancelWorkflowAsync(string entityName, int entityId, int userId, string? reason)
	{
		try
		{
			var instance = await _db.WorkflowInstances
				.Include(i => i.Steps)
				.FirstOrDefaultAsync(i => i.TargetEntity == entityName && i.TargetEntityId == entityId && i.Status == WorkflowState.PendingApproval);
			if (instance == null) return ResponseDTO.Error("No pending workflow for this request.");

			var now = DateTime.UtcNow;
			foreach (var step in instance.Steps.Where(s => s.Status == WorkflowState.PendingApproval))
			{
				step.Status = WorkflowState.Canceled;
				step.ActionDate = now;
				step.ActionByUserId = userId;
				step.Comment = Trim300(string.IsNullOrWhiteSpace(reason) ? "Cancelled" : "Cancelled: " + reason);
			}
			instance.Status = WorkflowState.Canceled;
			await ApplyEntityStatusAsync(instance, RequestStatus.Cancelled, userId);
			await _db.SaveChangesAsync();
			return ResponseDTO.Succeeded("Cancelled");
		}
		catch (Exception ex)
		{
			_logger?.LogError(ex, "CancelWorkflowAsync {Entity} {Id}", entityName, entityId);
			return ResponseDTO.Error("Error " + ex.Message);
		}
	}

	public async Task<WorkflowActorCheck> CheckCanActAsync(int stepInstanceId, int userId)
	{
		var step = await _db.WorkflowStepInstances.Include(s => s.WorkflowInstance).FirstOrDefaultAsync(s => s.Id == stepInstanceId);
		if (step == null || step.Status != WorkflowState.PendingApproval)
			return new WorkflowActorCheck { Kind = WorkflowActorKind.None, Reason = "Step is not pending." };
		return await WorkflowAccess.CheckAsync(_db, step, step.WorkflowInstance.TargetEntity, userId);
	}

	// =============================================================== core

	private sealed class RunContext
	{
		public int RequesterUserId { get; init; }
		public int? ManagerOverrideUserId { get; init; }
		public Dictionary<string, object?> Values { get; init; } = new();
	}

	/// <summary>
	/// Walks the steps after <paramref name="afterStepOrder"/>: skips steps whose condition is false or that have no valid approver,
	/// creates the first real pending step and returns it. When no step is left the workflow is completed (returns null).
	/// </summary>
	private async Task<WorkflowStepInstance?> ActivateNextAsync(WorkflowInstance instance, List<WorkflowStep> steps, int afterStepOrder, RunContext ctx, int? lastActorUserId)
	{
		var now = DateTime.UtcNow;
		var alreadyApprovedBy = new HashSet<int>(
			(instance.Steps ?? new List<WorkflowStepInstance>())
				.Where(s => s.Status == WorkflowState.Approved && s.ActionByUserId.HasValue)
				.Select(s => s.ActionByUserId!.Value));
		if (instance.Id != 0)
		{
			foreach (var id in await _db.WorkflowStepInstances
				         .Where(s => s.WorkflowInstanceId == instance.Id && s.Status == WorkflowState.Approved)
				         .Select(s => s.ActionByUserId ?? s.AssignedToUserId)
				         .ToListAsync())
				if (id.HasValue) alreadyApprovedBy.Add(id.Value);
		}
		if (lastActorUserId.HasValue) alreadyApprovedBy.Add(lastActorUserId.Value);

		foreach (var step in steps.Where(s => s.StepOrder > afterStepOrder).OrderBy(s => s.StepOrder))
		{
			// ---------------- 1. condition ----------------
			string? conditionNote = null;
			if (!string.IsNullOrWhiteSpace(step.Condition))
			{
				bool applies;
				try
				{
					applies = WorkflowConditionEvaluator.Evaluate(step.Condition, ctx.Values);
				}
				catch (WorkflowConditionException ex)
				{
					applies = true; // fail-safe: a broken condition never removes an approval
					conditionNote = "Condition error, step applied: " + ex.Message;
					_logger?.LogWarning("Workflow step {Step} condition error: {Error}", step.Id, ex.Message);
				}

				if (!applies)
				{
					AddSkipped(instance, step, ctx, now, "Skipped - condition not met: " + step.Condition);
					if (step.IsFinalStep) break;
					continue;
				}
			}

			// ---------------- 2. approver ----------------
			var (userId, role, skipReason) = await ResolveApproverAsync(step, ctx);
			if (skipReason == null && userId.HasValue && alreadyApprovedBy.Contains(userId.Value))
				skipReason = "Skipped - already approved by the same approver in a previous step";

			if (skipReason != null)
			{
				AddSkipped(instance, step, ctx, now, skipReason);
				if (step.IsFinalStep) break;
				continue;
			}

			var pending = new WorkflowStepInstance
			{
				WorkflowInstance = instance,
				WorkflowInstanceId = instance.Id,
				StepId = step.Id,
				AssignedToUserId = userId,
				AssignedRole = role,
				RequesterUserId = ctx.RequesterUserId,
				Status = WorkflowState.PendingApproval,
				ActionDate = now,
				Comment = conditionNote,
				DueAt = DueAt(step, now)
			};
			AddStep(instance, pending);
			return pending;
		}

		await CompleteAsync(instance, ctx, lastActorUserId);
		return null;
	}

	public async Task<List<LoqaHR.Dtos.Leave.StepsDto>> ExpectedStepsAsync(int workflowInstanceId)
	{
		var result = new List<LoqaHR.Dtos.Leave.StepsDto>();
		var instance = await _db.WorkflowInstances.AsNoTracking().FirstOrDefaultAsync(w => w.Id == workflowInstanceId);
		if (instance == null || (instance.Status != WorkflowState.PendingApproval && instance.Status != WorkflowState.Submitted)) return result;

		var created = await _db.WorkflowStepInstances.AsNoTracking().Where(s => s.WorkflowInstanceId == instance.Id)
			.Select(s => new { Order = s.Step.StepOrder, s.Status, s.ActionByUserId, s.AssignedToUserId, s.RequesterUserId, Final = s.Step.IsFinalStep })
			.ToListAsync();
		if (created.Count == 0) return result;
		if (created.Any(c => c.Final && c.Status != WorkflowState.Skipped && c.Status != WorkflowState.Rejected)) return result;   // the final step is already reached
		var afterOrder = created.Max(c => c.Order);
		var requesterId = created[0].RequesterUserId;

		// approvers who already approved, or will have approved when the waiting step is done
		var approvedBy = new HashSet<int>(created.Where(c => c.Status == WorkflowState.Approved || c.Status == WorkflowState.PendingApproval)
			.Select(c => c.ActionByUserId ?? c.AssignedToUserId).Where(i => i.HasValue).Select(i => i!.Value));

		var steps = await _db.WorkflowSteps.AsNoTracking()
			.Where(s => s.WorkflowTypeId == instance.WorkflowTypeId && s.Version == instance.WorkflowVersion && s.StepOrder > afterOrder)
			.OrderBy(s => s.StepOrder).ToListAsync();
		if (steps.Count == 0) return result;

		var ctx = await BuildContextAsync(instance, requesterId, null);
		var names = new Dictionary<int, string>();
		foreach (var step in steps)
		{
			if (!string.IsNullOrWhiteSpace(step.Condition))
			{
				bool applies;
				try { applies = WorkflowConditionEvaluator.Evaluate(step.Condition, ctx.Values); }
				catch (WorkflowConditionException) { applies = true; }
				if (!applies)
				{
					if (step.IsFinalStep) break;
					continue;
				}
			}
			var (userId, role, skip) = await ResolveApproverAsync(step, ctx);
			if (skip == null && userId.HasValue && approvedBy.Contains(userId.Value)) skip = "same approver";
			if (skip != null)
			{
				if (step.IsFinalStep) break;
				continue;
			}
			if (userId.HasValue) approvedBy.Add(userId.Value);
			string name = role ?? FallbackRole;
			if (userId.HasValue)
			{
				if (!names.TryGetValue(userId.Value, out var n))
				{
					n = await _db.Users.IgnoreQueryFilters().Where(u => u.Id == userId.Value)
						.Select(u => (u.FirstName + " " + (u.LastName ?? "")).Trim()).FirstOrDefaultAsync() ?? "";
					names[userId.Value] = n;
				}
				name = n;
			}
			result.Add(new LoqaHR.Dtos.Leave.StepsDto
			{
				Id = 0,
				StepOrder = step.StepOrder,
				AssignedToUserId = userId,
				AssignedToUserName = name,
				RequesterUserId = requesterId,
				RequesterUserName = "",
				Status = WorkflowState.Submitted,
				IsExpected = true,
				ApproverKind = step.SpecificUserId.HasValue ? "User" : !string.IsNullOrWhiteSpace(step.Role) ? "Role" : $"Manager{(step.ManagerLevel is >= 1 and <= 3 ? step.ManagerLevel.Value : 1)}",
			});
			if (step.IsFinalStep) break;
		}
		return result;
	}

	/// <summary>Returns (user, role, skipReason). Exactly one of user / role is set when skipReason is null.</summary>
	private async Task<(int? userId, string? role, string? skipReason)> ResolveApproverAsync(WorkflowStep step, RunContext ctx)
	{
		if (step.SpecificUserId.HasValue)
		{
			bool active = await _db.Users.AnyAsync(u => u.Id == step.SpecificUserId.Value);   // AppUser filter = active users of tenant
			if (!active)
				return (null, FallbackRole, null);   // approver left / blocked -> HR handles it (never silently skip a named approver)
			if (step.SpecificUserId.Value == ctx.RequesterUserId)
				return (null, null, "Skipped - requester is the approver of this step");
			return (step.SpecificUserId.Value, null, null);
		}

		if (!string.IsNullOrWhiteSpace(step.Role))
		{
			bool roleExists = await _db.Roles.AnyAsync(r => r.Name == step.Role);
			return (null, roleExists ? step.Role : FallbackRole, null);
		}

		int level = step.ManagerLevel is >= 1 and <= 3 ? step.ManagerLevel.Value : 1;
		int? managerId = level == 1 && ctx.ManagerOverrideUserId.HasValue
			? ctx.ManagerOverrideUserId
			: (await GetManagerAtLevelAsync(ctx.RequesterUserId, level))?.Id;

		if (!managerId.HasValue)
			return (null, null, $"Skipped - no manager at level {level}");
		if (managerId.Value == ctx.RequesterUserId)
			return (null, null, "Skipped - requester is his own manager");
		return (managerId, null, null);
	}

	/// <summary>Exact manager at <paramref name="level"/> (1 = direct manager). Null when the chain is shorter or loops.</summary>
	public async Task<AppUser?> GetManagerAtLevelAsync(int userId, int level)
	{
		var visited = new HashSet<int> { userId };
		var current = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
		for (int i = 0; i < level; i++)
		{
			if (current?.ParentId == null || current.ParentId.Value == 0 || !visited.Add(current.ParentId.Value)) 
				return current;//null
			int parentId = current.ParentId.Value;
			current = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == parentId);
			if (current == null) return null;
		}
		return current;
	}

	/// <summary>Kept for compatibility with existing callers (old name / behaviour: highest manager found up to the level).</summary>
	public async Task<AppUser?> GetRequesterManagerAsync(int RequesterUserId, int managerLevel)
	{
		for (int l = Math.Clamp(managerLevel, 1, 3); l >= 1; l--)
		{
			var m = await GetManagerAtLevelAsync(RequesterUserId, l);
			if (m != null) return m;
		}
		return null;
	}

	public Task<AppUser?> GetApproverManagerAsync(int userId, int managerLevel) => GetRequesterManagerAsync(userId, managerLevel);

	private async Task CompleteAsync(WorkflowInstance instance, RunContext ctx, int? approvedBy)
	{
		instance.Status = WorkflowState.Approved;
		await ApplyEntityStatusAsync(instance, RequestStatus.Approved, approvedBy);
	}

	private async Task ApplyEntityStatusAsync(WorkflowInstance instance, RequestStatus status, int? actionBy)
	{
		var entry = WorkflowEntityRegistry.Find(instance.TargetEntity);
		if (entry == null)
		{
			_logger?.LogWarning("Workflow target entity {Entity} is not registered in WorkflowEntityRegistry", instance.TargetEntity);
			return;
		}
		var entity = await _db.FindAsync(entry.ModelType, instance.TargetEntityId);
		if (entity == null) return;
		entry.ApplyStatus(entity, status, actionBy, DateTime.UtcNow);

		// NEW (recruitment): modules react to the final decision (in the same SaveChanges as the decision)
		foreach (var h in _decisionHandlers.Where(h => h.Handles(instance.TargetEntity)))
		{
			try { await h.OnDecisionAsync(instance.TargetEntity, instance.TargetEntityId, status, actionBy); }
			catch (Exception ex) { _logger?.LogError(ex, "Decision handler {Entity} {Id}", instance.TargetEntity, instance.TargetEntityId); }
		}
	}

	private async Task<RunContext> BuildContextAsync(WorkflowInstance instance, int requesterUserId, int? managerOverride)
	{
		var entity = await WorkflowEntityRegistry.LoadEntityAsync(_db, instance.TargetEntity, instance.TargetEntityId);

		var requester = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == requesterUserId);
		var roles = await WorkflowAccess.GetUserRolesAsync(_db, requesterUserId);
		return new RunContext
		{
			RequesterUserId = requesterUserId,
			ManagerOverrideUserId = managerOverride,
			Values = WorkflowEntityRegistry.BuildConditionValues(entity, requester, roles)
		};
	}

	private async Task<List<WorkflowStep>> LoadActiveVersionStepsAsync(int workflowTypeId)
	{
		// FIX: the old code took Steps.First() from ALL versions
		var all = await _db.WorkflowSteps.Where(s => s.WorkflowTypeId == workflowTypeId && s.IsActive).ToListAsync();
		if (all.Count == 0) return all;
		int version = all.Max(s => s.Version);
		return all.Where(s => s.Version == version).OrderBy(s => s.StepOrder).ToList();
	}

	private void AddSkipped(WorkflowInstance instance, WorkflowStep step, RunContext ctx, DateTime now, string reason) =>
		AddStep(instance, new WorkflowStepInstance
		{
			WorkflowInstance = instance,
			WorkflowInstanceId = instance.Id,
			StepId = step.Id,
			RequesterUserId = ctx.RequesterUserId,
			Status = WorkflowState.Skipped,
			ActionDate = now,
			Comment = Trim300(reason)
		});

	private void AddStep(WorkflowInstance instance, WorkflowStepInstance step)
	{
		step.TenantId = instance.TenantId;
		if (instance.Id == 0)
		{
			instance.Steps ??= new List<WorkflowStepInstance>();
			instance.Steps.Add(step);
		}
		else
		{
			_db.WorkflowStepInstances.Add(step);
		}
	}

	private static void ApplyActor(WorkflowStepInstance step, int userId, WorkflowActorCheck check)
	{
		step.ActionByUserId = userId;
		step.DelegationId = check.DelegationId;
		step.OnBehalfOfUserId = check.Kind switch
		{
			WorkflowActorKind.Delegate => check.OnBehalfOfUserId ?? step.AssignedToUserId,
			WorkflowActorKind.Override => step.AssignedToUserId,
			_ => null
		};
	}

	public async Task<ResponseDTO> ReassignStepsAsync(IReadOnlyCollection<int> stepInstanceIds, int newAssigneeUserId, string? reason, int byUserId)
	{
		var ids = stepInstanceIds.Distinct().ToList();
		if (ids.Count == 0) return ResponseDTO.Error("Choose the approval steps to reassign");
		if (ids.Count > 200) return ResponseDTO.Error("Reassign 200 steps at most at once");

		var byRoles = await WorkflowAccess.GetUserRolesAsync(_db, byUserId);
		if (!byRoles.Any(r => WorkflowAccess.OverrideRoles.Contains(r, StringComparer.OrdinalIgnoreCase)))
			return ResponseDTO.Error("Only HR can reassign approvals");
		return await MoveStepsAsync(ids, newAssigneeUserId, reason, byUserId, byOwner: false);
	}

	/// <summary>
	/// The approver of a waiting step hands it to someone else. Only the person the step is assigned to by name
	/// can do it (not a role step, not a delegate acting for him), and the reason is required.
	/// </summary>
	public async Task<ResponseDTO> ForwardStepAsync(int stepInstanceId, int newAssigneeUserId, string? reason, int byUserId)
	{
		if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("Write why you are forwarding this approval");
		if (reason.Trim().Length > 200) return ResponseDTO.Error("The reason can't be longer than 200 characters");
		if (newAssigneeUserId == byUserId) return ResponseDTO.Error("Choose someone else");
		var step = await _db.WorkflowStepInstances.AsNoTracking()
			.Where(s => s.Id == stepInstanceId)
			.Select(s => new { s.AssignedToUserId, s.AssignedRole, s.Status })
			.FirstOrDefaultAsync();
		if (step == null) return ResponseDTO.Error("Approval step not found");
		if (step.AssignedToUserId != byUserId || !string.IsNullOrEmpty(step.AssignedRole))
			return ResponseDTO.Error("Only the approver of this step can forward it");
		return await MoveStepsAsync(new List<int> { stepInstanceId }, newAssigneeUserId, reason, byUserId, byOwner: true);
	}

	/// <summary>Moves pending steps to a new approver (HR reassign, or the approver forwarding his own step).</summary>
	private async Task<ResponseDTO> MoveStepsAsync(List<int> ids, int newAssigneeUserId, string? reason, int byUserId, bool byOwner)
	{

		var assignee = await _db.Users.AsNoTracking().Where(u => u.Id == newAssigneeUserId)
			.Select(u => new { u.Id, u.Status, Name = (u.FirstName + " " + (u.LastName ?? "")).Trim() }).FirstOrDefaultAsync();
		if (assignee == null) return ResponseDTO.Error("The new approver was not found");
		if (assignee.Status != UserStatus.Active) return ResponseDTO.Error("The new approver is not an active user");

		var steps = await _db.WorkflowStepInstances
			.Include(s => s.WorkflowInstance)
			.Include(s => s.Step)
			.Where(s => ids.Contains(s.Id))
			.ToListAsync();
		if (steps.Count != ids.Count) return ResponseDTO.Error("Approval step not found");

		var errors = new List<string>();
		foreach (var s in steps)
		{
			if (s.Status != WorkflowState.PendingApproval || (s.WorkflowInstance.Status != WorkflowState.PendingApproval && s.WorkflowInstance.Status != WorkflowState.Submitted))
				errors.Add($"Step {s.Id}: no longer waiting for approval");
			else if (s.RequesterUserId == newAssigneeUserId)
				errors.Add($"Step {s.Id}: the requester can not approve his own request");
			else if (s.AssignedToUserId == newAssigneeUserId && string.IsNullOrEmpty(s.AssignedRole))
				errors.Add($"Step {s.Id}: already assigned to this approver");
			else if (byOwner && (s.AssignedToUserId != byUserId || !string.IsNullOrEmpty(s.AssignedRole)))
				errors.Add($"Step {s.Id}: only its approver can forward it");
		}
		if (errors.Count > 0) return ResponseDTO.ErrorData(string.Join(" | ", errors), errors);

		var oldIds = steps.Where(s => s.AssignedToUserId.HasValue).Select(s => s.AssignedToUserId!.Value)
			.Concat(steps.Select(s => s.RequesterUserId)).Append(byUserId).Distinct().ToList();
		var names = await _db.Users.AsNoTracking().Where(u => oldIds.Contains(u.Id))
			.ToDictionaryAsync(u => u.Id, u => (u.FirstName + " " + (u.LastName ?? "")).Trim());
		string NameOf(int? id) => id.HasValue && names.TryGetValue(id.Value, out var n) ? n : "";

		var now = DateTime.UtcNow;
		var why = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
		var previousOwners = new List<(int UserId, string Request, string Requester)>();
		foreach (var s in steps)
		{
			var from = s.AssignedToUserId.HasValue ? NameOf(s.AssignedToUserId) : (s.AssignedRole ?? FallbackRole);
			if (s.AssignedToUserId.HasValue && s.AssignedToUserId != newAssigneeUserId)
				previousOwners.Add((s.AssignedToUserId.Value, WorkflowEntityRegistry.DisplayName(s.WorkflowInstance.TargetEntity), NameOf(s.RequesterUserId)));
			s.EscalatedFromUserId = s.AssignedToUserId;
			s.AssignedToUserId = newAssigneeUserId;
			s.AssignedRole = null;                              // a role step becomes a personal step
			s.EscalatedAt = null;
			s.DueAt = s.Step != null ? DueAt(s.Step, now) : null; // fresh time limit for the new approver
			s.UpdatedBy = byUserId;
			s.UpdatedAt = now;
			s.Comment = Trim300(byOwner
				? $"Forwarded by {NameOf(byUserId)}: {why}"
				: $"Reassigned by {NameOf(byUserId)} from {from}" + (why == null ? "" : ": " + why));
		}
		await _db.SaveChangesAsync();   // the audit trail keeps the old and new approver of each step

		// notify the new approver (one message per request) and the previous ones
		foreach (var g in steps.GroupBy(s => s.WorkflowInstanceId))
		{
			var s = g.First();
			var display = WorkflowEntityRegistry.DisplayName(s.WorkflowInstance.TargetEntity);
			await SafePush(newAssigneeUserId, byOwner
				? $"{NameOf(byUserId)} forwarded {display} from {NameOf(s.RequesterUserId)} to you: {why}"
				: $"{display} from {NameOf(s.RequesterUserId)} was reassigned to you and is waiting for your approval.");
			if (_emails != null)
			{
				try { await _emails.ApprovalNeededAsync(new[] { newAssigneeUserId }, display, NameOf(s.RequesterUserId)); }
				catch (Exception ex) { _logger?.LogWarning(ex, "Reassign e-mail failed"); }
			}
		}
		if (!byOwner)   // the approver forwarding his own step doesn't need to be told
			foreach (var p in previousOwners.Distinct())
				await SafePush(p.UserId, $"{p.Request} from {p.Requester} was reassigned to {assignee.Name}.");

		return ResponseDTO.Succeeded(byOwner ? "Forwarded" : "Reassigned", steps.Count);
	}

	private async Task NotifyAssigneesAsync(WorkflowStepInstance? pending, WorkflowInstance instance, RunContext ctx)
	{
		if (pending == null) return;
		string requester = await _db.Users.Where(u => u.Id == ctx.RequesterUserId).Select(u => u.FirstName + " " + u.LastName).FirstOrDefaultAsync() ?? "";
		string msg = $"{WorkflowEntityRegistry.DisplayName(instance.TargetEntity)} from {requester.Trim()} is waiting for your approval.";

		var targets = new HashSet<int>();
		if (pending.AssignedToUserId.HasValue)
		{
			targets.Add(pending.AssignedToUserId.Value);
			foreach (var d in await WorkflowAccess.DelegatesOfAsync(_db, pending.AssignedToUserId.Value, instance.TargetEntity, DateTime.Today))
				targets.Add(d);
		}
		foreach (var t in targets) await SafePush(t, msg);

		// e-mail too, queued in the background (company setting Workflow.EmailNotifications = false turns it off)
		if (_emails != null && targets.Count > 0)
			await _emails.ApprovalNeededAsync(targets, WorkflowEntityRegistry.DisplayName(instance.TargetEntity), requester.Trim());
	}

	private async Task SafePush(int userId, string message)
	{
		try { await _push.SendPushToUser(userId, message, NotificationTitle, NotiTypeEnum.Workflow); }
		catch (Exception ex) { _logger?.LogWarning(ex, "Workflow push to {User} failed", userId); }
	}

	/// <summary>When the approver should act by (UTC): the step's SLA, else the default, else no limit.</summary>
	public DateTime? DueAt(WorkflowStep step, DateTime fromUtc)
	{
		var hours = step.SlaHours ?? (_settings?.Current.Int(TenantSettingsCatalog.Keys.DefaultSlaHours) ?? 0);
		return hours > 0 ? fromUtc.AddHours(hours) : null;
	}

	private static string? Trim300(string? s) => s == null ? null : s.Length <= 300 ? s : s.Substring(0, 300);
}
