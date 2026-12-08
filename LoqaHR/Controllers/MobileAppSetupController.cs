using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Permission;
using LoqaHR.Services.MobileAppSetup;
using LoqaHR.Services.Permission;
using LoqaHRAPI.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class MobileAppSetupController : BaseController
    {
        private readonly IMobileAppSetup _srvs;

        public MobileAppSetupController(IMobileAppSetup srvs)
        {
            _srvs = srvs;
        }

        [HttpGet(APIRoutes.MobileAppSetupRoute.GetAll)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _srvs.GetAll();
            return Ok(result);
        }
        /*
        [HttpPost(APIRoutes.MobileAppSetupRoute.CreateNew)]
        public async Task<IActionResult> CreateNew([FromBody] CreatePermissionType request)
        {
            var result = await _Permission.CreateNew(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.MobileAppSetupRoute.Update)]
        public async Task<IActionResult> UpdatePermissionRequest([FromBody] UpdatePermissionType request)
        {
            var result = await _Permission.UpdateRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.MobileAppSetupRoute.Delete)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            await _Permission.DeleteRequest(id);
            var _result = ResponseDTO.Succeeded("Deleted");
            return Ok(_result);
        }*/
    }
}
