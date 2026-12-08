using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Permission;
using LoqaHR.Dtos.TimeKeeper;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Permission;
using LoqaHR.Services.TimeKeeper;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class TimeKeeperController : BaseController
    {
        private readonly ITimeKeeper _Srvs;

        public TimeKeeperController(ITimeKeeper Permission)
        {
            _Srvs = Permission;
        }

        [HttpGet(APIRoutes.TimeKeeperRoute.GetAll)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _Srvs.GetAll();

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.TimeKeeperRoute.CreateNew)]
        public async Task<IActionResult> CreateNew([FromBody] CreateTimeKeeper request)
        {
            var result = await _Srvs.CreateNew(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.TimeKeeperRoute.Update)]
        public async Task<IActionResult> UpdatePermissionRequest([FromBody] UpdateTimeKeeper request)
        {
            var result = await _Srvs.UpdateRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.TimeKeeperRoute.Delete)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            await _Srvs.DeleteRequest(id);
            var _result = ResponseDTO.Succeeded("Deleted");
            return Ok(_result);
        }
    }
}
