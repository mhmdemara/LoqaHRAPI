using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.Workflow;

namespace LoqaHR.Services.Workflow;

public interface IApprovalService
{
    Task<ResponseDTO> PendingForApprove(WorkflowState _WorkflowState, ApprovalFilter _serch,int userId, bool isAdmin = false, bool OldEmployee = false);
    Task<ResponseDTO> ApproveStepAsync(ApproveRejectDto model, int userId);
    Task<ResponseDTO> RejectStepAsync(ApproveRejectDto model, int userId);
    Task<ResponseDTO> ReassignStepsAsync(ReassignStepsDto model, int userId);

    /// <summary>Done, waiting and expected approval steps of one request (requester, its approvers, HR).</summary>
    Task<ResponseDTO> RequestStepsAsync(string targetEntity, int entityId, int userId);
}
