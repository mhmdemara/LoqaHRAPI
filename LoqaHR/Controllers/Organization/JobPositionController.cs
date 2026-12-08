using LoqaHR.Dtos.Organization;
using LoqaHR.Services.Organization;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>Job positions (title, department, reports-to, grade, approved seats).</summary>
    [Authorize]
    [ApiController]
    public class JobPositionController : BaseController
    {
        private readonly IOrganizationService _org;

        public JobPositionController(IOrganizationService org)
        {
            _org = org;
        }

        [HttpGet(APIRoutes.JobPositionRoute.GetAll)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _org.GetJobPositions();
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.JobPositionRoute.Create)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Create([FromBody] CreateJobPosition request)
        {
            var result = await _org.CreateJobPosition(request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.JobPositionRoute.Update)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Update([FromBody] UpdateJobPosition request)
        {
            var result = await _org.UpdateJobPosition(request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.JobPositionRoute.Delete)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Delete([FromBody] int id)
        {
            var result = await _org.DeleteJobPosition(id);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }
}
