using LoqaHR.Access.DbContext;
using LoqaHR.Dtos.WorkerRelatives;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Relatives;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class RelativesController : BaseController
    {
        private readonly IRelatives _Relatives;

        public RelativesController(IRelatives Relatives)
        {
            _Relatives = Relatives;
        }

        //[HttpGet(APIRoutes.Relatives.GetRelativesTypes)]
        //public async Task<IActionResult> GetRelativesTypes()
        //{
        //    return Ok(await _Relatives.GetRelativesTypes());
        //}

        [HttpGet(APIRoutes.Relatives.GetRequests)]
        public async Task<IActionResult> GetRelativesRequests()
        {

            var result = await _Relatives.GetRequests(HttpContext.GetUserId());

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.Relatives.CreateRequest)]
        public async Task<IActionResult> CreateRelativesRequest([FromBody] CreateRelativesRequest request)
        {
            var result = await _Relatives.CreateRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.Relatives.UpdateRequest)]
        public async Task<IActionResult> UpdateRequest([FromBody] UpdateRelativesRequest request)
        {
            var result = await _Relatives.UpdateRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.Relatives.DeleteRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            var _result = await _Relatives.DeleteRequest(id);
            return Ok(_result);
        }
    }
}
