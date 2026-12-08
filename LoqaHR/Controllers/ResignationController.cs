using LoqaHR.Access.DbContext;
using LoqaHR.Dtos.Resignation;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Resignation;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class ResignationController : BaseController
    {
        private readonly IResignation _Resignation;
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public ResignationController(IResignation Resignation,
            AppDbContext context,
            IWebHostEnvironment webHostEnvironment)
        {
            _Resignation = Resignation;
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        [HttpGet(APIRoutes.Resignation.GetResignationTypes)]
        
        public async Task<IActionResult> GetResignationTypes()
        {
            return Ok(await _Resignation.GetResignationTypes());
        }

        [HttpGet(APIRoutes.Resignation.getAllResignationRequests)]
        [Authorize(Roles ="admin,hr")]
        public async Task<IActionResult> GetAllResignationRequests()
        {
            var result = await _Resignation.GetResignationRequests(0);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpGet(APIRoutes.Resignation.GetRequestById)]
        public async Task<IActionResult> GetByID(int Id)
        {
            var userId = HttpContext.GetUserId();
            var result = await _Resignation.GetRequestById(Id, userId);
            return Ok(result);
        }

        [HttpGet(APIRoutes.Resignation.GetRequestByUser)]
        public async Task<IActionResult> GetByUser(int id = 0)
        {
            if(id == 0)
                id = HttpContext.GetUserId();
            var result = await _Resignation.GetRequestByUser(id);
            return Ok(result);
        }

        [HttpGet(APIRoutes.Resignation.GetResignationRequests)]
        public async Task<IActionResult> GetResignationRequests()
        {
            var result = await _Resignation.GetResignationRequests(HttpContext.GetUserId());

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.Resignation.CreateResignationRequest)]
        public async Task<IActionResult> CreateResignationRequest([FromBody] CreateResignationRequest request)
        {
            var result = await _Resignation.CreateResignationRequest(request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.Resignation.UpdateResignationRequest)]
        public async Task<IActionResult> UpdateResignationRequest([FromBody] UpdateResignationRequest request)
        {
            var result = await _Resignation.UpdateResignationRequest(request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.Resignation.DeleteResignationRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
           var _result = await _Resignation.DeleteRequest(id);
            return Ok(_result);
        }
    }
}
