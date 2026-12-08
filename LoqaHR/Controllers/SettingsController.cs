using LoqaHR.Services.Settings;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class SettingsController : BaseController
    {
        private readonly ISettings _settings;

        public SettingsController(ISettings settings)
        {
            _settings = settings;
        }
        [AllowAnonymous]
        [HttpGet(APIRoutes.Settings.GetAppSettings)]
        public async Task<IActionResult> GetAppSettings()
        {
            var result = await _settings.GetAppSettingsAsync();

            if (!result.IsSuccess) return BadRequest(result.Message);

            return Ok(result);
        }


        [AllowAnonymous]
        [HttpGet(APIRoutes.Settings.GetAzureConfig)]
        public async Task<IActionResult> GetAzureConfig(string userEmail)
        {
            var result = await _settings.GetAzureConfigAsync(userEmail);

            if (!result.IsSuccess) return BadRequest(result.Message);

            return Ok(result);
        }
    }
}
