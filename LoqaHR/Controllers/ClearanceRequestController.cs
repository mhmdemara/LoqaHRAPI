using LoqaHR.Dtos.Clearance;
using LoqaHR.Services.Clearance;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class ClearanceRequestController : BaseController
    {
        private readonly IClearance _interFace;

        public ClearanceRequestController(IClearance interFace)
        {
            _interFace = interFace;
        }


        [HttpGet(APIRoutes.Clearance.GetAllClearanceRequests)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAllRequests()
        {
            var result = await _interFace.GetAllRequests();
            return Ok(result);
        }

        [HttpGet(APIRoutes.Clearance.GetAllRequestsERP)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAllRequestsERP()
        {
            var result = await _interFace.GetAllRequestsERP();
            return Ok(result);
        }

        [HttpGet(APIRoutes.Clearance.GetClearanceRequests)]
        public async Task<IActionResult> GetRequests()
        {
            var result = await _interFace.GetRequests(HttpContext.GetUserId());
            return Ok(result);
        }
        [HttpGet(APIRoutes.Clearance.GetRequestById)]
        public async Task<IActionResult> GetByID(int Id)
        {
            // HR / admin preview any clearance; an employee only his own
            var isHr = User.IsInRole("admin") || User.IsInRole("hr") || User.IsInRole("superadmin");
            var userId = isHr ? 0 : HttpContext.GetUserId();
            var result = await _interFace.GetRequestById(Id, userId);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Clearance.CreateClearanceRequest)]
        public async Task<IActionResult> CreateRequest([FromBody] CreateClearanceRequest request)
        {
            var result = await _interFace.CreateRequest(request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Clearance.UpdateClearanceRequest)]
        public async Task<IActionResult> UpdateRequest([FromBody] UpdateClearanceRequest request)
        {
            var result = await _interFace.UpdateRequest(request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Clearance.DeleteClearanceRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
           var result = await _interFace.DeleteRequest(id);
            return Ok(result);
        }
    }
}
