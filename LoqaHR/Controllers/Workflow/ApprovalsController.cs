using LoqaHR.Access.Enum;
using Microsoft.Extensions.DependencyInjection;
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
        private readonly IServiceScopeFactory _scopes;

        public ApprovalsController(IApprovalService approvalService, IServiceScopeFactory scopes)
        {
            _approvalService = approvalService;
            _scopes = scopes;
        }

        /// <summary>
        /// Approve or reject several waiting steps with one comment. Each step runs on its own (own scope and
        /// save), with the same rights checks as a single approval; the answer lists what failed and why.
        /// </summary>
        [HttpPost(APIRoutes.WorkflowApproval.BulkAction)]
        public async Task<IActionResult> BulkAction([FromBody] BulkActionDto model)
        {
            var ids = (model?.StepInstanceIds ?? new()).Distinct().ToList();
            if (ids.Count == 0) return Ok(LoqaHR.Access.Dtos.ResponseDTO.Error("Choose the requests first"));
            if (ids.Count > 100) return Ok(LoqaHR.Access.Dtos.ResponseDTO.Error("Act on 100 requests at most at once"));
            var reject = string.Equals(model!.Action, "Reject", StringComparison.OrdinalIgnoreCase);
            if (reject && string.IsNullOrWhiteSpace(model.Comment)) return Ok(LoqaHR.Access.Dtos.ResponseDTO.Error("A comment is required to reject"));

            var userId = HttpContext.GetUserId();
            var result = new BulkActionResultDto();
            foreach (var id in ids)
            {
                using var scope = _scopes.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<IApprovalService>();
                var dto = new ApproveRejectDto { StepInstanceId = id, Comment = model.Comment ?? string.Empty };
                LoqaHR.Access.Dtos.ResponseDTO r;
                try { r = reject ? await service.RejectStepAsync(dto, userId) : await service.ApproveStepAsync(dto, userId); }
                catch (Exception ex) { r = LoqaHR.Access.Dtos.ResponseDTO.Error(ex.Message); }
                result.Items.Add(new BulkActionItemDto { StepInstanceId = id, Succeeded = r.IsSuccess, Message = r.IsSuccess ? null : r.Message });
            }
            result.Succeeded = result.Items.Count(i => i.Succeeded);
            result.Failed = result.Items.Count - result.Succeeded;
            return Ok(result.Succeeded > 0
                ? LoqaHR.Access.Dtos.ResponseDTO.Succeeded("Done", result)
                : LoqaHR.Access.Dtos.ResponseDTO.ErrorData(result.Items.FirstOrDefault()?.Message ?? "Nothing was done", result));
        }

        /// <summary>Request types, requesters and approvers in a list: scope = mine (default), all, inactive.</summary>
        [HttpGet(APIRoutes.WorkflowApproval.FilterOptions)]
        public async Task<IActionResult> FilterOptions([FromQuery] string? scope = "mine")
        {
            var userId = HttpContext.GetUserId();
            var isHr = User.IsInRole("admin") || User.IsInRole("hr");
            if (scope is "all" or "inactive" && !isHr) return Forbid();
            var result = await _approvalService.FilterOptions(WorkflowState.PendingApproval, userId, scope is "all" or "inactive", scope == "inactive");
            return Ok(result);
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

        /// <summary>
        /// The approver of a waiting step hands it to another person, with a required reason. Only the person the
        /// step is assigned to by name can do it; HR / admin use reassignStep(s) for anyone's steps.
        /// </summary>
        [HttpPost(APIRoutes.WorkflowApproval.ForwardStep)]
        public async Task<IActionResult> ForwardStep([FromBody] ReassignStepDto model)
            => Ok(await _approvalService.ForwardStepAsync(model ?? new ReassignStepDto(), HttpContext.GetUserId()));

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
