using System.Threading.Tasks;
using LoqaHR.Dtos.Workflow;

namespace LoqaHR.Services.Workflow;

/// <summary>
/// NEW: lets a module describe its own workflow requests in the approvals inbox / request details
/// (title, requester, info lines) without adding a case to ApprovalService.
/// Register with services.AddScoped&lt;IWorkflowRequestDetailsProvider, MyProvider&gt;().
/// </summary>
public interface IWorkflowRequestDetailsProvider
{
	bool Handles(string targetEntity);

	Task<RequestDataDTO?> GetDetailsAsync(string targetEntity, int entityId);
}

/// <summary>
/// NEW (recruitment batch 2): called by the engine after the final status (Approved / Rejected / Cancelled)
/// was written to the request, in the same unit of work. Register with
/// services.AddScoped&lt;IWorkflowDecisionHandler, MyHandler&gt;().
/// </summary>
public interface IWorkflowDecisionHandler
{
	bool Handles(string targetEntity);

	Task OnDecisionAsync(string targetEntity, int entityId, LoqaHR.Access.Enum.RequestStatus status, int? actionByUserId);
}
