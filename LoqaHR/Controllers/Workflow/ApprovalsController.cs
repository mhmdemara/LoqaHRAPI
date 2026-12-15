using LoqaHR.Access.Enum;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Workflow;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers.Workflow
{

    [ApiController]
    [Authorize]
    public class ApprovalsController : BaseController
    {
        private readonly IApprovalService _approvalService;

        public ApprovalsController(IApprovalService approvalService)
        {
            _approvalService = approvalService;
        }

        [HttpGet(APIRoutes.WorkflowApproval.PendingForApprove)]
        public async Task<IActionResult> PendingForApprove([FromQuery] ApprovalFilter? _serch = null)
        {
            if (_serch == null)
                _serch = new ApprovalFilter();
            var userId = HttpContext.GetUserId();
            var steps = await _approvalService.PendingForApprove(WorkflowState.PendingApproval, _serch, userId);
            return Ok(steps);
        }


        [HttpGet(APIRoutes.WorkflowApproval.AllPendingRequests)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> AllPendingRequests([FromQuery] ApprovalFilter? _serch = null)
        {
            if (_serch == null)
                _serch = new ApprovalFilter();
            var userId = HttpContext.GetUserId();
            var steps = await _approvalService.PendingForApprove(WorkflowState.PendingApproval, _serch, userId, true);
            return Ok(steps);
        }

        [HttpGet(APIRoutes.WorkflowApproval.InactivePendingRequests)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> inactivePendingRequests([FromQuery] ApprovalFilter? _serch = null)
        {
            if (_serch == null)
                _serch = new ApprovalFilter();
            var userId = HttpContext.GetUserId();
            var steps = await _approvalService.PendingForApprove(WorkflowState.PendingApproval, _serch, userId, true , true);
            return Ok(steps);
        }

        [HttpGet(APIRoutes.WorkflowApproval.GetApprovedTrans)]
        public async Task<IActionResult> GetApprovedTrans([FromQuery] ApprovalFilter? _serch = null)
        {
            if (_serch == null)
                _serch = new ApprovalFilter();
            var userId = HttpContext.GetUserId();
            var steps = await _approvalService.PendingForApprove(_serch.WorkflowState ?? WorkflowState.Approved, _serch, userId);
            return Ok(steps);
        }

        [HttpPost(APIRoutes.WorkflowApproval.ApproveStep)]
        public async Task<IActionResult> ApproveStep([FromBody] ApproveRejectDto model)
        {
            var userId = HttpContext.GetUserId();
            var result = await _approvalService.ApproveStepAsync(model, userId);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkflowApproval.RejectStep)]
        public async Task<IActionResult> RejectStep([FromBody] ApproveRejectDto model)
        {
            var userId = HttpContext.GetUserId();
            var result = await _approvalService.RejectStepAsync(model, userId);
            return Ok(result);
        }


        /// <summary>Done, waiting and expected approval steps of a request (?entity=ResignationRequests&amp;id=12).</summary>
        [HttpGet(APIRoutes.WorkflowApproval.RequestSteps)]
        public async Task<IActionResult> RequestSteps([FromQuery] string entity, [FromQuery] int id)
        {
            var result = await _approvalService.RequestStepsAsync(entity, id, HttpContext.GetUserId());
            return Ok(result);
        }

        /// <summary>HR / admin: move a pending approval step to another approver.</summary>
        [HttpPost(APIRoutes.WorkflowApproval.ReassignStep)]
        [Authorize(Roles = "admin,hr,superadmin")]
        public async Task<IActionResult> ReassignStep([FromBody] ReassignStepDto model)
        {
            var result = await _approvalService.ReassignStepsAsync(new ReassignStepsDto
            {
                StepInstanceIds = new() { model.StepInstanceId }, NewAssigneeUserId = model.NewAssigneeUserId, Reason = model.Reason,
            }, HttpContext.GetUserId());
            return Ok(result);
        }

        /// <summary>HR / admin: move several pending steps (e.g. of an approver who left) to one approver.</summary>
        [HttpPost(APIRoutes.WorkflowApproval.ReassignSteps)]
        [Authorize(Roles = "admin,hr,superadmin")]
        public async Task<IActionResult> ReassignSteps([FromBody] ReassignStepsDto model)
        {
            var result = await _approvalService.ReassignStepsAsync(model, HttpContext.GetUserId());
            return Ok(result);
        }
    }
}
