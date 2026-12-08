using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.WorkFlow;
using LoqaHR.Dtos.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Workflow;

public class WorkflowTypeService : IWorkflowTypeService
{
	private readonly AppDbContext _db;

	public WorkflowTypeService(AppDbContext db)
	{
		_db = db;
	}

	public async Task<ResponseDTO> GetWorkflowTypesDDL()
	{
		return ResponseDTO.Succeeded("success", await _db.WorkflowTypes
			.Where(w => w.IsActive)
			.Select(x => new WorkflowTypeDDLDto { Id = x.Id, Name = x.Name })
			.ToListAsync());
	}

	public async Task<ResponseDTO> GetAllAsync()
	{
		return ResponseDTO.Succeeded("success", await _db.WorkflowTypes
			.Select(wt => new WorkflowTypeDto { Id = wt.Id, Name = wt.Name, IsActive = wt.IsActive, TargetEntity = wt.TargetEntity })
			.ToListAsync());
	}

	public async Task<ResponseDTO> GetByIdAsync(int id)
	{
		var wt = await _db.WorkflowTypes.FirstOrDefaultAsync(w => w.Id == id);
		if (wt == null)
			return ResponseDTO.Error("Not found");   // FIX: the error was created but not returned

		// FIX: return only the current (latest active) version, not the steps of every version mixed together
		var steps = await _db.WorkflowSteps.Where(s => s.WorkflowTypeId == id && s.IsActive).ToListAsync();
		int version = steps.Count == 0 ? 0 : steps.Max(s => s.Version);

		return ResponseDTO.Succeeded("success", new WorkflowTypeDto
		{
			Id = wt.Id,
			Name = wt.Name,
			IsActive = wt.IsActive,
			TargetEntity = wt.TargetEntity,
			WorkflowSteps = steps.Where(s => s.Version == version).OrderBy(s => s.StepOrder).Select(xx => new WorkFlowStepsDto
			{
				Condition = xx.Condition,
				IsFinalStep = xx.IsFinalStep,
				ManagerLevel = xx.ManagerLevel,
				Role = xx.Role,
				SpecificUserId = xx.SpecificUserId,
				StepOrder = xx.StepOrder,
				SlaHours = xx.SlaHours,
				EscalateToManager = xx.EscalateToManager
			}).ToList()
		});
	}

	public async Task<ResponseDTO> CreateAsync(CreateWorkflowTypeDto model)
	{
		var type = await _db.WorkflowTypes.FirstOrDefaultAsync(t => t.Id == model.TypeId);
		if (type == null)
			return ResponseDTO.Error("Workflow type not exists");

		var steps = (model.WorkflowSteps ?? new List<WorkFlowStepsDto>()).OrderBy(s => s.StepOrder).ToList();
		var errors = await ValidateStepsAsync(type.TargetEntity, steps);
		if (errors.Count > 0)
			return ResponseDTO.ErrorData("Invalid workflow steps", errors);

		await CreateNewStepVersionAsync(model.TypeId, steps.Select(s => new WorkflowStep
		{
			StepOrder = s.StepOrder,
			IsFinalStep = s.IsFinalStep,
			Role = string.IsNullOrWhiteSpace(s.Role) ? null : s.Role.Trim(),
			SpecificUserId = s.SpecificUserId,
			ManagerLevel = s.SpecificUserId == null && string.IsNullOrWhiteSpace(s.Role) ? (s.ManagerLevel ?? 1) : null,
			Condition = string.IsNullOrWhiteSpace(s.Condition) ? null : s.Condition.Trim(),
			SlaHours = s.SlaHours,
			EscalateToManager = s.EscalateToManager && s.SlaHours.HasValue
		}).ToList());

		return ResponseDTO.Succeeded();
	}

	public async Task<List<WorkflowStep>> CreateNewStepVersionAsync(int workflowTypeId, List<WorkflowStep> newSteps)
	{
		int currentVersion = await _db.WorkflowSteps.Where(s => s.WorkflowTypeId == workflowTypeId).MaxAsync(s => (int?)s.Version) ?? 0;
		int newVersion = currentVersion + 1;

		var stepsToAdd = newSteps.Select(s => new WorkflowStep
		{
			WorkflowTypeId = workflowTypeId,
			StepOrder = s.StepOrder,
			IsFinalStep = s.IsFinalStep,
			Role = s.Role,
			SpecificUserId = s.SpecificUserId,
			ManagerLevel = s.ManagerLevel,
			Condition = s.Condition,
			SlaHours = s.SlaHours,
			EscalateToManager = s.EscalateToManager,
			Version = newVersion,
			IsActive = true
		}).ToList();
		_db.WorkflowSteps.AddRange(stepsToAdd);

		// FIX: deactivate ALL older versions (running requests keep using their own version)
		foreach (var old in await _db.WorkflowSteps.Where(s => s.WorkflowTypeId == workflowTypeId && s.Version < newVersion && s.IsActive).ToListAsync())
			old.IsActive = false;

		await _db.SaveChangesAsync();
		return stepsToAdd;
	}

	public async Task<ResponseDTO> DeleteAsync(int id)
	{
		var workflowType = await _db.WorkflowTypes.FirstOrDefaultAsync(w => w.Id == id);
		if (workflowType == null)
			return ResponseDTO.Error("Workflow type not exists");

		// FIX: FKs are NoAction -> deleting a used type failed with a DB error
		if (await _db.WorkflowInstances.AnyAsync(i => i.WorkflowTypeId == id))
		{
			workflowType.IsActive = false;
			await _db.SaveChangesAsync();
			return ResponseDTO.Succeeded("Workflow type is used by requests, it was deactivated instead of deleted");
		}

		_db.WorkflowSteps.RemoveRange(_db.WorkflowSteps.Where(s => s.WorkflowTypeId == id));
		_db.WorkflowTypes.Remove(workflowType);
		await _db.SaveChangesAsync();
		return ResponseDTO.Succeeded("Workflow type Deleted Successfully");
	}

	// =============================================================== conditions

	public ResponseDTO GetTargetEntities()
	{
		return ResponseDTO.Succeeded("success", WorkflowEntityRegistry.All
			.Select(e => new WorkflowTargetEntityDto { Name = e.Name, DisplayName = e.DisplayName })
			.OrderBy(e => e.DisplayName)
			.ToList());
	}

	public ResponseDTO GetConditionFields(string targetEntity)
	{
		if (WorkflowEntityRegistry.Find(targetEntity) == null)
			return ResponseDTO.Error("Unknown request type: " + targetEntity);

		return ResponseDTO.Succeeded("success", WorkflowEntityRegistry.ConditionFields(targetEntity)
			.Select(f => new WorkflowConditionFieldDto { Name = f.Name, Type = f.Type, Options = f.Options })
			.ToList());
	}

	public async Task<ResponseDTO> ValidateConditionAsync(ValidateConditionDto model)
	{
		var entry = WorkflowEntityRegistry.Find(model.TargetEntity);
		if (entry == null)
			return ResponseDTO.Error("Unknown request type: " + model.TargetEntity);

		var fields = WorkflowEntityRegistry.ConditionFields(model.TargetEntity).Select(f => f.Name);
		var error = WorkflowConditionEvaluator.Validate(model.Condition, fields);
		var result = new ValidateConditionResultDto
		{
			IsValid = error == null,
			Error = error,
			Fields = error == null ? WorkflowConditionEvaluator.FieldsOf(model.Condition) : new List<string>()
		};

		if (result.IsValid && model.TestEntityId.HasValue)
		{
			var entity = await WorkflowEntityRegistry.LoadEntityAsync(_db, model.TargetEntity, model.TestEntityId.Value);
			if (entity == null)
				return ResponseDTO.Error($"Request #{model.TestEntityId} not found");

			int requesterId = (int)(entry.ModelType.GetProperty("UserId")?.GetValue(entity) ?? 0);
			var requester = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == requesterId);
			var roles = await WorkflowAccess.GetUserRolesAsync(_db, requesterId);
			var values = WorkflowEntityRegistry.BuildConditionValues(entity, requester, roles);
			try
			{
				result.TestResult = WorkflowConditionEvaluator.Evaluate(model.Condition, values);
				result.TestValues = result.Fields.ToDictionary(f => f, f => values.TryGetValue(f, out var v) ? v : null);
			}
			catch (WorkflowConditionException ex)
			{
				result.IsValid = false;
				result.Error = ex.Message;
			}
		}

		return ResponseDTO.Succeeded(result.IsValid ? "Condition is valid" : "Condition is not valid", result);
	}

	private async Task<List<string>> ValidateStepsAsync(string targetEntity, List<WorkFlowStepsDto> steps)
	{
		var errors = new List<string>();
		if (steps.Count == 0)
		{
			errors.Add("Add at least one step");
			return errors;
		}
		if (steps.GroupBy(s => s.StepOrder).Any(g => g.Count() > 1))
			errors.Add("Step order must be unique");
		if (!steps.Last().IsFinalStep)
			errors.Add("Last step must be final step");

		var fields = WorkflowEntityRegistry.ConditionFields(targetEntity).Select(f => f.Name).ToList();
		var roleNames = await _db.Roles.Select(r => r.Name!).ToListAsync();

		foreach (var s in steps)
		{
			string prefix = $"Step {s.StepOrder}: ";
			int sources = (s.SpecificUserId.HasValue ? 1 : 0) + (string.IsNullOrWhiteSpace(s.Role) ? 0 : 1);
			if (sources > 1)
				errors.Add(prefix + "choose either a specific user or a role, not both");
			if (s.SpecificUserId.HasValue && !await _db.Users.AnyAsync(u => u.Id == s.SpecificUserId.Value))
				errors.Add(prefix + $"user {s.SpecificUserId} not found or inactive");
			if (!string.IsNullOrWhiteSpace(s.Role) && !roleNames.Contains(s.Role.Trim(), StringComparer.OrdinalIgnoreCase))
				errors.Add(prefix + $"role '{s.Role}' not found");
			if (sources == 0 && s.ManagerLevel.HasValue && (s.ManagerLevel < 1 || s.ManagerLevel > 3))
				errors.Add(prefix + "manager level must be between 1 and 3");

			if (s.SlaHours.HasValue && (s.SlaHours < 1 || s.SlaHours > 720))
				errors.Add(prefix + "time to act must be between 1 and 720 hours");

			var conditionError = WorkflowConditionEvaluator.Validate(s.Condition, fields);
			if (conditionError != null)
				errors.Add(prefix + "condition - " + conditionError);
		}
		return errors;
	}
}
