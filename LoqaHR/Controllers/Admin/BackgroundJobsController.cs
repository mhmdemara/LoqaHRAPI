using LoqaHR.Dtos.BackgroundJobs;
using LoqaHR.Services.BackgroundJobs;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Background jobs monitor. Jobs are platform-wide (every company), so only the platform admin (superadmin)
    /// can see their payloads and retry or cancel them.
    /// </summary>
    [Authorize(Roles = "superadmin")]
    [ApiController]
    public class BackgroundJobsController : BaseController
    {
        private readonly IBackgroundJobAdminService _jobs;

        public BackgroundJobsController(IBackgroundJobAdminService jobs)
        {
            _jobs = jobs;
        }

        private IActionResult Reply(LoqaHR.Access.Dtos.ResponseDTO result) => result.IsSuccess ? Ok(result) : BadRequest(result);

        [HttpGet(APIRoutes.BackgroundJobsRoute.GetAll)]
        public async Task<IActionResult> GetAll([FromQuery] BackgroundJobFilterDto filter) => Reply(await _jobs.GetJobsAsync(filter));

        [HttpGet(APIRoutes.BackgroundJobsRoute.GetById)]
        public async Task<IActionResult> GetById([FromQuery] Guid id) => Reply(await _jobs.GetJobAsync(id));

        [HttpGet(APIRoutes.BackgroundJobsRoute.Stats)]
        public async Task<IActionResult> Stats() => Reply(await _jobs.GetStatsAsync());

        [HttpPost(APIRoutes.BackgroundJobsRoute.Create)]
        public async Task<IActionResult> Create([FromBody] CreateBackgroundJobDto request) => Reply(await _jobs.CreateJobAsync(request));

        [HttpPost(APIRoutes.BackgroundJobsRoute.Retry)]
        public async Task<IActionResult> Retry([FromBody] Guid id) => Reply(await _jobs.RetryAsync(id));

        /// <summary>?jobType=notifications.email (optional)</summary>
        [HttpPost(APIRoutes.BackgroundJobsRoute.RetryDeadLetters)]
        public async Task<IActionResult> RetryDeadLetters([FromQuery] string? jobType) => Reply(await _jobs.RetryDeadLettersAsync(jobType));

        [HttpPost(APIRoutes.BackgroundJobsRoute.Cancel)]
        public async Task<IActionResult> Cancel([FromBody] Guid id) => Reply(await _jobs.CancelAsync(id));

        [HttpPost(APIRoutes.BackgroundJobsRoute.Delete)]
        public async Task<IActionResult> Delete([FromBody] Guid id) => Reply(await _jobs.DeleteJobAsync(id));

        [HttpGet(APIRoutes.BackgroundJobsRoute.Recurring)]
        public async Task<IActionResult> Recurring() => Reply(await _jobs.GetRecurringAsync());

        [HttpPost(APIRoutes.BackgroundJobsRoute.CreateRecurring)]
        public async Task<IActionResult> CreateRecurring([FromBody] CreateRecurringJobDto request) => Reply(await _jobs.CreateRecurringAsync(request));

        [HttpPost(APIRoutes.BackgroundJobsRoute.UpdateRecurring)]
        public async Task<IActionResult> UpdateRecurring([FromBody] UpdateRecurringJobDto request) => Reply(await _jobs.UpdateRecurringAsync(request));

        [HttpPost(APIRoutes.BackgroundJobsRoute.DeleteRecurring)]
        public async Task<IActionResult> DeleteRecurring([FromBody] int id) => Reply(await _jobs.DeleteRecurringAsync(id));

        [HttpPost(APIRoutes.BackgroundJobsRoute.TriggerRecurring)]
        public async Task<IActionResult> TriggerRecurring([FromBody] int id) => Reply(await _jobs.TriggerRecurringAsync(id));
    }
}
