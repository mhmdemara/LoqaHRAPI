using LoqaHR.Access.Dtos;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Jobs;
using LoqaHR.Services.Integration;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// D365 outbox: approved requests and asset changes waiting to be sent, sent, or failed (with the reason).
    /// The job "erp-outbox" sends them every 10 minutes; here an admin can retry, skip, queue an old request or run it now.
    /// </summary>
    [Authorize(Roles = "superadmin,admin,hr,ITSupport")]
    [ApiController]
    public class ErpSyncController : BaseController
    {
        private readonly IErpOutboxService _outbox;
        private readonly IBackgroundJobQueue _jobs;

        public ErpSyncController(IErpOutboxService outbox, IBackgroundJobQueue jobs)
        {
            _outbox = outbox;
            _jobs = jobs;
        }

        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        public class EnqueueRequest
        {
            public string TargetEntity { get; set; } = "";
            public int EntityId { get; set; }
        }

        [HttpGet(APIRoutes.ErpSyncRoute.GetAll)]
        public async Task<IActionResult> GetAll([FromQuery] ErpOutboxFilter filter) => Result(await _outbox.GetAll(filter));

        [HttpGet(APIRoutes.ErpSyncRoute.Summary)]
        public async Task<IActionResult> Summary() => Result(await _outbox.Summary());

        [HttpPost(APIRoutes.ErpSyncRoute.Retry)]
        public async Task<IActionResult> Retry(int id) => Result(await _outbox.Retry(id));

        [HttpPost(APIRoutes.ErpSyncRoute.Skip)]
        public async Task<IActionResult> Skip(int id) => Result(await _outbox.Skip(id));

        /// <summary>Queues an approved request by hand (for example one approved before the outbox existed).</summary>
        [HttpPost(APIRoutes.ErpSyncRoute.Enqueue)]
        public async Task<IActionResult> Enqueue([FromBody] EnqueueRequest request)
            => Result(await _outbox.Enqueue(request?.TargetEntity ?? "", request?.EntityId ?? 0));

        /// <summary>Starts the send job now for the current company (in the background).</summary>
        [HttpPost(APIRoutes.ErpSyncRoute.RunNow)]
        public async Task<IActionResult> RunNow()
        {
            var tenantId = int.TryParse(User.FindFirst("tenantId")?.Value, out var t) ? t : (int?)null;
            var jobId = await _jobs.EnqueueAsync(new ErpOutboxPushPayload { TenantId = tenantId });
            return Ok(ResponseDTO.Succeeded("Started", jobId));
        }
    }
}
