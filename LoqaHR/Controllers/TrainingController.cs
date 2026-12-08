using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Training;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Training;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class TrainingController : BaseController
    {
        private readonly ITraining _Training;

        public TrainingController(ITraining Training)
        {
            _Training = Training;
        }

        [HttpGet(APIRoutes.Training.GetTrainingTypes)]
        public async Task<IActionResult> GetTrainingTypes()
        {
            return Ok(await _Training.GetTrainingTypes());
        }
        [HttpGet(APIRoutes.Training.GetAllTrainingRequests)]
        [Authorize(Roles ="admin,hr")]
        public async Task<IActionResult> GetAllTrainingRequests()
        {

            var result = await _Training.GetTrainingRequests(0);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpGet(APIRoutes.Training.GetTrainingRequests)]
        public async Task<IActionResult> GetTrainingRequests()
        {

            var result = await _Training.GetTrainingRequests(HttpContext.GetUserId());

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpGet(APIRoutes.Training.GetRequestById)]
        public async Task<IActionResult> GetByID(int Id)
        {
            var userId = HttpContext.GetUserId();
            var result = await _Training.GetRequestById(Id, 0);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Training.CreateTrainingRequest)]
        public async Task<IActionResult> CreateTrainingRequest([FromBody] CreateTrainingRequest request)
        {
            var result = await _Training.CreateTrainingRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.Training.UpdateTrainingRequest)]
        public async Task<IActionResult> UpdateTrainingRequest([FromBody] UpdateTrainingRequest request)
        {
            var result = await _Training.UpdateTrainingRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.Training.DeleteTrainingRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            await _Training.DeleteRequest(id);
            var _result = ResponseDTO.Succeeded("Deleted");
            return Ok(_result);
        }
    }
}
