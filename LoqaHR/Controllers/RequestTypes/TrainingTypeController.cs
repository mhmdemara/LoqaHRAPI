using LoqaHR.Dtos.RequestTypes;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.RequestTypes;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Training types setup. Anyone signed in can read them (request forms need the list);
    /// only admin / hr can change them.
    /// </summary>
    [Authorize]
    [ApiController]
    public class TrainingTypeController : BaseController
    {
        private readonly ITrainingType _service;

        public TrainingTypeController(ITrainingType service)
        {
            _service = service;
        }

        [HttpGet(APIRoutes.TrainingTypeRoute.GetAll)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _service.GetAll();
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet(APIRoutes.TrainingTypeRoute.GetByID)]
        public async Task<IActionResult> GetByID(int id)
        {
            var result = await _service.GetByID(id);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost(APIRoutes.TrainingTypeRoute.CreateNew)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> CreateNew([FromBody] CreateTrainingType request)
        {
            var result = await _service.CreateNew(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost(APIRoutes.TrainingTypeRoute.Update)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Update([FromBody] UpdateTrainingType request)
        {
            var result = await _service.UpdateRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost(APIRoutes.TrainingTypeRoute.Delete)]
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
