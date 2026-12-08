using LoqaHR.Access.DbContext;
using LoqaHR.Dtos.WorkerEducation;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.WorkerEducation;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class HRMWorkerEducationController : BaseController
    {

        private readonly IWorkerEducation _Srvc;
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public HRMWorkerEducationController(IWorkerEducation Srvc,
            AppDbContext context,
            IWebHostEnvironment webHostEnvironment)
        {
            _Srvc = Srvc;
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }


        [HttpGet(APIRoutes.WorkerEducation.GetWorkerEducation)]
        public async Task<IActionResult> GetWorkerEducation()
        {
            var _result = await _Srvc.GetWorkerEducationRequests(HttpContext.GetUserId());
            return Ok(_result);
        }
        [HttpGet(APIRoutes.WorkerEducation.GetEducationLevel)]
        public async Task<IActionResult> GetEducationLevel()
        {
            var _result = await _Srvc.GetEducation();
            return Ok(_result);
        }
        [HttpPost(APIRoutes.WorkerEducation.CreateWorkerEducation)]
        public async Task<IActionResult> CreateWorkerEducation([FromBody] CreateWorkerEducationRequest request)
        {
            var result = await _Srvc.CreateWorkerEducationRequest(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerEducation.UpdateWorkerEducation)]
        public async Task<IActionResult> UpdateWorkerEducation([FromBody] UpdateWorkerEducationRequest request)
        {
            var result = await _Srvc.UpdateWorkerEducationRequest(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerEducation.DeleteWorkerEducation)]
        public async Task<IActionResult> DeleteWorkerEducation([FromBody] int id)
        {
           var result = await _Srvc.DeleteRequest(id);
            return Ok(result);
        }
    }
}
