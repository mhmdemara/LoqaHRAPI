using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.HRModels;
using LoqaHR.Dtos.WorkerCourses;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.WorkerCourses;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class HRMWorkerCoursesController : BaseController
    {
        private readonly IWorkerCourses _Srvc;
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public HRMWorkerCoursesController(IWorkerCourses Srvc,
            AppDbContext context,
            IWebHostEnvironment webHostEnvironment)
        {
            _Srvc = Srvc;
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }


        [HttpGet(APIRoutes.WorkerCourses.GetWorkerCourses)]
       // [ProducesResponseType(typeof(Response<WorkerCoursesRequestDto>), 200)]
        public async Task<IActionResult> GetWorkerCourses()
        {
            var _result = await _Srvc.GetWorkerCoursesRequests(HttpContext.GetUserId());
            return Ok(_result);
        }
        [HttpGet(APIRoutes.WorkerCourses.GetCourses)]
        [ProducesResponseType(typeof(ResponseListDTO<HRMCoursesModel>), 200)]
        public async Task<IActionResult> GetCourses()
        {
            var _result = await _Srvc.GetCourses();
            return Ok(_result);
        }
        [HttpPost(APIRoutes.WorkerCourses.CreateCourses)]
        [ProducesResponseType(typeof(ResponseDTO), 200)]
        public async Task<IActionResult> CreateSkillsRequest([FromBody] CreateWorkerCoursesRequest request)
        {
            var result = await _Srvc.CreateWorkerCoursesRequest(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerCourses.UpdateCourses)]
        [ProducesResponseType(typeof(ResponseDTO), 200)]
        public async Task<IActionResult> UpdateSkillsRequest([FromBody] UpdateWorkerCoursesRequest request)
        {
            var result = await _Srvc.UpdateWorkerCoursesRequest(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerCourses.DeleteCourses)]
        [ProducesResponseType(typeof(ResponseDTO), 200)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
           var result = await _Srvc.DeleteRequest(id);
            return Ok(result);
        }
    }
}
