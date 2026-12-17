using System.Threading.Tasks;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Workflow;

namespace LoqaHR.Services.Workflow;

public interface IWorkflowEngineService
{
	/// <summary>Unchanged signature (used by all request repos).</summary>
	Task<ResponseDTO> StartWorkflowAsync(string entityName, int entityId, int requesterUserId, int? managerUserId);

	Task<ResponseDTO> MoveToNextStepAsync(ApproveRejectDto model, int approvedByUserId);

	Task<ResponseDTO> RejectWorkflow(ApproveRejectDto model, int approvedByUserId);

	/// <summary>NEW: can this user approve / reject the step (assignee, role, delegate, HR override)?</summary>
	Task<WorkflowActorCheck> CheckCanActAsync(int stepInstanceId, int userId);

	/// <summary>
	/// NEW (recruitment): the requester / HR cancels a request that is still waiting for approval.
	/// Pending steps become Canceled, the instance Canceled and the request gets RequestStatus.Cancelled.
	/// </summary>
	Task<ResponseDTO> CancelWorkflowAsync(string entityName, int entityId, int userId, string? reason);

	/// <summary>
	/// NEW: HR / admin moves pending steps to another active approver (e.g. the approver is away or left).
	/// The step keeps its place in the workflow, gets a new time limit, and the new approver is notified.
	/// </summary>
	Task<ResponseDTO> ReassignStepsAsync(IReadOnlyCollection<int> stepInstanceIds, int newAssigneeUserId, string? reason, int byUserId);

	/// <summary>Only the approver named on the waiting step can forward it; the reason is required.</summary>
	Task<ResponseDTO> ForwardStepAsync(int stepInstanceId, int newAssigneeUserId, string? reason, int byUserId);

	/// <summary>
	/// NEW: the steps the workflow is expected to create after the current one (read only, nothing is saved):
	/// conditions evaluated on today's data, approvers resolved as the engine would, steps without an approver left out.
	/// </summary>
	Task<List<LoqaHR.Dtos.Leave.StepsDto>> ExpectedStepsAsync(int workflowInstanceId);
}
