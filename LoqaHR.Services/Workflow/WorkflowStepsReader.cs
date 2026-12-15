using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.Leave;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Workflow;

/// <summary>
/// The approval steps of a request as the timelines show them: approver (or role), status, date, comment,
/// who really acted (delegate / HR override) and the approver a step was reassigned or escalated from.
/// </summary>
public static class WorkflowStepsReader
{
	public static async Task<List<StepsDto?>> ForEntityAsync(AppDbContext db, string targetEntity, int entityId)
	{
		var instanceId = await db.WorkflowInstances
			.Where(w => w.TargetEntity == targetEntity && w.TargetEntityId == entityId)
			.OrderByDescending(w => w.Id)
			.Select(w => (int?)w.Id)
			.FirstOrDefaultAsync();
		return instanceId.HasValue ? await ForInstanceAsync(db, instanceId.Value) : new List<StepsDto?>();
	}

	public static async Task<List<StepsDto?>> ForInstanceAsync(AppDbContext db, int workflowInstanceId)
	{
		var rows = await db.WorkflowStepInstances
			.Where(s => s.WorkflowInstanceId == workflowInstanceId)
			.OrderBy(s => s.Id)
			.Select(s => new
			{
				s.Id, s.AssignedToUserId, s.AssignedRole, s.RequesterUserId, s.Comment, s.ActionDate, s.Status,
				s.ActionByUserId, s.OnBehalfOfUserId, s.EscalatedFromUserId, StepOrder = (int?)s.Step.StepOrder,
			})
			.ToListAsync();

		var ids = rows.SelectMany(r => new[] { r.AssignedToUserId, (int?)r.RequesterUserId, r.ActionByUserId, r.OnBehalfOfUserId, r.EscalatedFromUserId })
			.Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToList();
		// IgnoreQueryFilters: names of users who left still show in the history
		var names = ids.Count == 0
			? new Dictionary<int, string>()
			: await db.Users.IgnoreQueryFilters().Where(u => ids.Contains(u.Id))
				.Select(u => new { u.Id, u.FirstName, u.LastName })
				.ToDictionaryAsync(u => u.Id, u => (u.FirstName + " " + (u.LastName ?? "")).Trim());
		string Name(int? id) => id.HasValue && names.TryGetValue(id.Value, out var n) ? n : string.Empty;

		return rows.Select(s => (StepsDto?)new StepsDto
		{
			Id = s.Id,
			StepOrder = s.StepOrder,
			AssignedToUserId = s.AssignedToUserId,
			AssignedToUserName = s.Status == WorkflowState.Skipped
				? "Skipped"
				: s.AssignedToUserId.HasValue ? Name(s.AssignedToUserId) : (s.AssignedRole ?? "HR"),
			RequesterUserId = s.RequesterUserId,
			RequesterUserName = Name(s.RequesterUserId),
			Comment = s.Comment,
			ActionDate = s.ActionDate,
			Status = s.Status,
			ActionByUserName = s.ActionByUserId.HasValue ? Name(s.ActionByUserId) : null,
			OnBehalfOfUserName = s.OnBehalfOfUserId.HasValue ? Name(s.OnBehalfOfUserId) : null,
			ReassignedFromUserName = s.EscalatedFromUserId.HasValue ? Name(s.EscalatedFromUserId) : null,
		}).ToList();
	}
}
