using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Settings;
using LoqaHR.ERPBasicCofig.Interfaces;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Settings;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// The settings of the signed-in user's company (attendance limits, approvals, employee records, recruitment,
    /// ERP connections…). Keys and defaults: TenantSettingsCatalog. Company admins only.
    /// </summary>
    [Authorize(Roles = "admin,superadmin")]
    [ApiController]
    public class CompanySettingsController : BaseController
    {
        private readonly ITenantSettings _settings;

        public CompanySettingsController(ITenantSettings settings) => _settings = settings;

        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        /// <summary>Every setting with its value (secrets: only whether one is stored).</summary>
        [HttpGet(APIRoutes.CompanySettingsRoute.Get)]
        public async Task<IActionResult> Get() => Result(await _settings.GetForEditAsync());

        /// <summary>
        /// { values: { "Attendance.CorrectionMaxDays": "15", … }, reset: ["Workflow.MaxEscalations"] }.
        /// Always 200: on a validation failure isSuccess = false and data = [{ key, message }] per field.
        /// </summary>
        [HttpPost(APIRoutes.CompanySettingsRoute.Save)]
        public async Task<IActionResult> Save([FromBody] SaveTenantSettingsDto request) =>
            Ok(await _settings.SaveAsync(request, HttpContext.GetUserId()));

        /// <summary>Tries to sign in to the ERP (Dynamics 365) with the saved settings.</summary>
        [HttpPost(APIRoutes.CompanySettingsRoute.TestErp)]
        public async Task<IActionResult> TestErp([FromServices] IERPAuthenticate erp)
        {
            var (ok, error) = await erp.TestConnectionAsync();
            return Ok(ok ? ResponseDTO.Succeeded("Connected") : ResponseDTO.Error(error ?? "Connection failed"));
        }
    }
}
