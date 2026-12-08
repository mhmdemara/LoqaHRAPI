using LoqaHR.Access.Tenant;
using LoqaHR.Dtos.Tenant;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Tenant;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers.Tenant
{
    [ApiController]

    public class TenantController : BaseController
    {
        private readonly ITenantService _interFace;
        private readonly ITenant _tenant;

        public TenantController(ITenantService interFace, ITenant tenant)
        {
            _interFace = interFace;
            _tenant = tenant;
        }

        [Authorize(Roles = "superadmin")]
        [HttpGet(APIRoutes.Tenant.Get)]
        public async Task<IActionResult> GetRequests()
        {
            var result = await _interFace.Get();
            return Ok(result);
        }

        [Authorize(Roles = "admin")]
        [HttpPost(APIRoutes.Tenant.CreateDefualtData)]
        public async Task<IActionResult> SetDefaultData([FromBody] TenantDefualtDto dto)
        {
            var _userid= HttpContext.GetUserId();

            var result = await _interFace.CreateDefualtData(_userid, dto.TenantId);
            return Ok(result);
        }
    }
}
