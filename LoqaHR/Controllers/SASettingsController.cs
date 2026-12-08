using LoqaHR.Core.SASettings;
using LoqaHR.Core.Settings;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;

[Authorize]
[ApiController]
public class SASettingsController : ControllerBase
{
    private readonly IDbSettings _dbSettings;
    private readonly ISASettings _saSettings;
    private readonly AppDbContext _context;
    public SASettingsController(IDbSettings dbSettings, AppDbContext context, ISASettings saSettings)
    {
        _dbSettings = dbSettings;
        _context = context;
        _saSettings = saSettings;
    }

    [HttpGet]
    [Route(APIRoutes.Settings.GetBasicSettings)]
    public async Task<IActionResult> GetBasicSettings()
    {
        try
        {
            var _result = ResponseDTO.Succeeded("Done");//, await _saSettings.GetBasicSettings());
            return StatusCode(StatusCodes.Status200OK, _result);
        }
        catch (Exception)
        {

            throw;
        }
    }

    [HttpGet]
    [Route(APIRoutes.Settings.GetMobileAppSettings)]
    public async Task<IActionResult> GetMobileAppSettings()
    {
        try
        {
            var _result = ResponseDTO.Succeeded("Done");//, await _saSettings.GetMobileAppSettings());
            return StatusCode(StatusCodes.Status200OK, _result);
        }
        catch (Exception)
        {

            throw;
        }
    }

    [HttpGet]
    [Route(APIRoutes.Settings.GetPaypalSettings)]
    public async Task<IActionResult> GetPaypalSettings()
    {
        try
        {
            var _result = ResponseDTO.Succeeded("Done");//, await _saSettings.GetPaypalSettings());
            return StatusCode(StatusCodes.Status200OK, _result);
        }
        catch (Exception)
        {

            throw;
        }
    }

    [HttpGet]
    [Route(APIRoutes.Settings.GetDashboardSettings)]
    public async Task<IActionResult> GetDashboardSettings()
    {
        try
        {
            var _result = ResponseDTO.Succeeded("Done");//, await _saSettings.GetDashboardSettings());
            return StatusCode(StatusCodes.Status200OK, _result);
        }
        catch (Exception)
        {

            throw;
        }
    }
}
