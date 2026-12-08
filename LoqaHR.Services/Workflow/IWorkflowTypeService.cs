using System.Collections.Generic;
using System.Threading.Tasks;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.WorkFlow;
using LoqaHR.Dtos.Workflow;

namespace LoqaHR.Services.Workflow;

public interface IWorkflowTypeService
{
	Task<ResponseDTO> GetWorkflowTypesDDL();

	Task<ResponseDTO> GetAllAsync();

	Task<ResponseDTO> GetByIdAsync(int id);

	/// <summary>Saves a new version of the steps of an existing workflow type (old versions are deactivated).</summary>
	Task<ResponseDTO> CreateAsync(CreateWorkflowTypeDto model);

	Task<List<WorkflowStep>> CreateNewStepVersionAsync(int workflowTypeId, List<WorkflowStep> newSteps);

	Task<ResponseDTO> DeleteAsync(int id);

	// ------------------------------ NEW: conditions ------------------------------

	/// <summary>Request types that can run a workflow (for dropdowns).</summary>
	ResponseDTO GetTargetEntities();

	/// <summary>Fields usable in WorkflowStep.Condition for a request type.</summary>
	ResponseDTO GetConditionFields(string targetEntity);

	/// <summary>Checks syntax / fields, and optionally evaluates against an existing request.</summary>
	Task<ResponseDTO> ValidateConditionAsync(ValidateConditionDto model);
}
