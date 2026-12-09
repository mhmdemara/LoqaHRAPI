using LoqaHR.Dtos.Employee;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Employee;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Probation evaluation criteria (the template). Anyone signed in can read them (managers evaluate);
    /// only admin / hr can change them.
    /// </summary>
    [Authorize]
    [ApiController]
    public class ProbationCriterionController : BaseController
    {
        private readonly IProbationCriterion _service;

        public ProbationCriterionController(IProbationCriterion service)
        {
            _service = service;
        }

        [HttpGet(APIRoutes.ProbationCriterionRoute.GetAll)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _service.GetAll();
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet(APIRoutes.ProbationCriterionRoute.GetByID)]
        public async Task<IActionResult> GetByID(int id)
        {
            var result = await _service.GetByID(id);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost(APIRoutes.ProbationCriterionRoute.CreateNew)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> CreateNew([FromBody] CreateProbationCriterion request)
        {
            var result = await _service.CreateNew(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost(APIRoutes.ProbationCriterionRoute.Update)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Update([FromBody] UpdateProbationCriterion request)
        {
            var result = await _service.UpdateRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost(APIRoutes.ProbationCriterionRoute.Delete)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Delete([FromBody] int id)
        {
            var result = await _service.DeleteRequest(id);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
