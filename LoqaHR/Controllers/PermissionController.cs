using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Permission;
using LoqaHR.Services.ExitVisa;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Permission;
using LoqaHRAPI.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using static LoqaHRAPI.Routes.APIRoutes;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class PermissionController : BaseController
    {
        private readonly IPermission _Permission;
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public PermissionController(IPermission Permission,
            AppDbContext context,
            IWebHostEnvironment webHostEnvironment)
        {
            _Permission = Permission;
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        [HttpGet(APIRoutes.Permission.GetPermissionTypes)]
        public async Task<IActionResult> GetPermissionTypes()
        {
            return Ok(await _Permission.GetPermissionTypes());
        }
        [HttpGet(APIRoutes.Permission.GetAllExcuseRequests)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAllExcuseRequests()
        {
            var result = await _Permission.GetPermissionRequests(0);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpGet(APIRoutes.Permission.GetPermissionRequests)]
        public async Task<IActionResult> GetPermissionRequests()
        {
            var result = await _Permission.GetPermissionRequests(HttpContext.GetUserId());

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpGet(APIRoutes.Permission.GetRequestById)]
        public async Task<IActionResult> GetByID(int Id)
        {
            var userId = HttpContext.GetUserId();
            var result = await _Permission.GetRequestById(Id, userId);
            return Ok(result);
        }

        [HttpGet(APIRoutes.Permission.GetByIdForAdmin)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetByIdForAdmin(int Id)
        {
            var result = await _Permission.GetRequestById(Id, 0);
            return Ok(result);
        }
        [HttpPost(APIRoutes.Permission.CreatePermissionRequest)]
        public async Task<IActionResult> CreatePermissionRequest([FromBody] CreatePermissionRequest request)
        {
            var result = await _Permission.CreatePermissionRequest(request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Permission.UpdatePermissionRequest)]
        public async Task<IActionResult> UpdatePermissionRequest([FromBody] UpdatePermissionRequest request)
        {
            var result = await _Permission.UpdatePermissionRequest(request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.Permission.DeletePermissionRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            await _Permission.DeleteRequest(id);
            var _result = ResponseDTO.Succeeded("Deleted");
            return Ok(_result);
        }
    }
}
