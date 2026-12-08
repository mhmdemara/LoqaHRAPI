using LoqaHR.Access.DbContext;
using LoqaHR.Dtos.WorkerExperience;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.WorkerExperience;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class HRMWorkerExperienceController : BaseController
    {
        private readonly IWorkerExperience _Srvc;
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public HRMWorkerExperienceController(IWorkerExperience Srvc,
            AppDbContext context,
            IWebHostEnvironment webHostEnvironment)
        {
            _Srvc = Srvc;
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }


        [HttpGet(APIRoutes.WorkerExperience.GetWorkerExperience)]
        public async Task<IActionResult> GetWorkerExperience()
        {
            var _result = await _Srvc.GetWorkerExperienceRequests(HttpContext.GetUserId());
            return Ok(_result);
        }
        [HttpPost(APIRoutes.WorkerExperience.CreateWorkerExperience)]
        public async Task<IActionResult> CreateWorkerExperience([FromBody] CreateWorkerExperienceRequest request)
        {
            var result = await _Srvc.CreateWorkerExperienceRequest(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerExperience.UpdateWorkerExperience)]
        public async Task<IActionResult> UpdateWorkerExperience([FromBody] UpdateWorkerExperienceRequest request)
        {
            var result = await _Srvc.UpdateWorkerExperienceRequest(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerExperience.DeleteWorkerExperience)]
        public async Task<IActionResult> DeleteWorkerExperience([FromBody] int id)
        {
           var result = await _Srvc.DeleteRequest(id);
            return Ok(result);
        }
    }
}
