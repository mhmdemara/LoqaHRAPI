using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Permission;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Permission;
using LoqaHRAPI.Controllers;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHR.API.Controllers.RequestTypes
{
    [Authorize]
    [ApiController]
    public class PermissionTypeController : BaseController
    {
        private readonly IPermissionType _Permission;

        public PermissionTypeController(IPermissionType Permission)
        {
            _Permission = Permission;
        }

        [HttpGet(APIRoutes.PermissionTypeRoute.GetAll)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _Permission.GetAll();

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.PermissionTypeRoute.CreateNew)]
        public async Task<IActionResult> CreateNew([FromBody] CreatePermissionType request)
        {
            var result = await _Permission.CreateNew(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.PermissionTypeRoute.Update)]
        public async Task<IActionResult> UpdatePermissionRequest([FromBody] UpdatePermissionType request)
        {
            var result = await _Permission.UpdateRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.PermissionTypeRoute.Delete)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            await _Permission.DeleteRequest(id);
            var _result = ResponseDTO.Succeeded("Deleted");
            return Ok(_result);
        }
    }
}
