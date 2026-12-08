using LoqaHR.Dtos.WorkerSkills;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.WorkerSkills;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class HRMWorkerSkillsController : BaseController
    {
        private readonly IWorkerSkills _Skills;

        public HRMWorkerSkillsController(IWorkerSkills Skills)
        {
            _Skills = Skills;
        }

        [HttpGet(APIRoutes.WorkerSkills.GetWorkerSkills)]
        public async Task<IActionResult> GetWorkerSkills()
        {
            var result = await _Skills.GetWorkerSkillsRequests(HttpContext.GetUserId());
            return Ok(result);
        }

        [HttpGet(APIRoutes.WorkerSkills.GetSkills)]
        public async Task<IActionResult> GetSkills()
        {
            return Ok(await _Skills.GetSkills());
        }

        [HttpGet(APIRoutes.WorkerSkills.GetRatingLevel)]
        public async Task<IActionResult> GetRatingLevel()
        {
            var result = await _Skills.GetRatingLevel();
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerSkills.CreateWorkerSkills)]
        public async Task<IActionResult> CreateSkillsRequest([FromBody] CreateWorkerSkillsRequest request)
        {
            var result = await _Skills.CreateWorkerSkillsRequest(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerSkills.UpdateWorkerSkills)]
        public async Task<IActionResult> UpdateSkillsRequest([FromBody] UpdateWorkerSkillsRequest request)
        {
            var result = await _Skills.UpdateWorkerSkillsRequest(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerSkills.DeleteWorkerSkills)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
           var result = await _Skills.DeleteRequest(id);
            return Ok(result);
        }
    }
}
