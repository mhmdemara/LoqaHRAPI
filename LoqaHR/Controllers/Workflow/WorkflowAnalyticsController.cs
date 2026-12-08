using LoqaHR.Services.Workflow;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>Approval times, time-limit (SLA) compliance, escalations and the requests overdue now.</summary>
    [Authorize(Roles = "admin,hr,superadmin")]
    [ApiController]
    public class WorkflowAnalyticsController : BaseController
    {
        private readonly IWorkflowSlaService _service;

        public WorkflowAnalyticsController(IWorkflowSlaService service)
        {
            _service = service;
        }

        /// <summary>?from=yyyy-MM-dd&amp;to=yyyy-MM-dd&amp;targetEntity= (requests created in the period; default last 30 days)</summary>
        [HttpGet(APIRoutes.WorkflowAnalyticsRoute.Summary)]
        public async Task<IActionResult> Summary([FromQuery] string? from, [FromQuery] string? to, [FromQuery] string? targetEntity)
        {
            var result = await _service.GetAnalytics(from, to, targetEntity);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }
}
