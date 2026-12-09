using System.Threading.Tasks;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Services.Recruitment;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;

/// <summary>
/// HRMS / ERP integration, pull mode (section 14). No user token: the ERP sends its API key in "X-Api-Key"
/// (one key per company, its setting RecruitmentErp.PullApiKey). Works only when the company's RecruitmentErp.Mode = Pull or Both.
///   GET  api/v1/Integration/erp/hires?take=50          -> hires ready to create (marked "Sent")
///   POST api/v1/Integration/erp/hires/{key}/ack       -> {"success":true,"employeeNumber":"E1045"} or {"success":false,"error":"..."}
/// The same key can be confirmed again with the same employee number (idempotent, BR-13).
/// </summary>
[AllowAnonymous]
[ApiController]
public class ErpIntegrationController : ControllerBase
{
    private readonly IHiringRepo _hiring;

    public ErpIntegrationController(IHiringRepo hiring) => _hiring = hiring;

    [HttpGet(APIRoutes.RecruitmentRoutes.ErpHires)]
    public async Task<IActionResult> Hires([FromQuery] int take = 50)
    {
        var tenant = await _hiring.TenantOfApiKeyAsync(Request.Headers["X-Api-Key"]);
        if (tenant == null) return Unauthorized();
        return Ok(ResponseDTO.Succeeded("Done", await _hiring.PullAsync(tenant.Value, take)));
    }

    [HttpPost(APIRoutes.RecruitmentRoutes.ErpAck)]
    public async Task<IActionResult> Ack(string key, [FromBody] ErpAckDto model)
    {
        var tenant = await _hiring.TenantOfApiKeyAsync(Request.Headers["X-Api-Key"]);
        if (tenant == null) return Unauthorized();
        var r = await _hiring.AckAsync(tenant.Value, key, model ?? new ErpAckDto());
        return r.IsSuccess ? Ok(r) : Conflict(r);
    }
}
