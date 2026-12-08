using LoqaHR.Dtos.Audit;
using LoqaHR.Services.Audit;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>Who changed what and when. A company sees its own changes; the platform admin sees all companies.</summary>
    [Authorize(Roles = "admin,hr,superadmin")]
    [ApiController]
    public class AuditLogController : BaseController
    {
        private readonly IAuditLogService _audit;

        public AuditLogController(IAuditLogService audit)
        {
            _audit = audit;
        }

        private bool AllCompanies => User.IsInRole("superadmin");

        [HttpGet(APIRoutes.AuditLogRoute.GetAll)]
        public async Task<IActionResult> GetAll([FromQuery] AuditLogFilterDto filter)
        {
            var result = await _audit.GetLogs(filter, AllCompanies);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpGet(APIRoutes.AuditLogRoute.GetById)]
        public async Task<IActionResult> GetById([FromQuery] long id)
        {
            var result = await _audit.GetLog(id, AllCompanies);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpGet(APIRoutes.AuditLogRoute.EntityNames)]
        public async Task<IActionResult> EntityNames()
        {
            var result = await _audit.GetEntityNames(AllCompanies);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }
}
