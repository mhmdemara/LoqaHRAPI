using LoqaHR.Dtos.BankInstallation;
using LoqaHR.Services.BankInstallation;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [ApiController]
    [Authorize]
    public class BankInstallationController : BaseController
    {
        private readonly IBankInstallation _interFace;

        public BankInstallationController(IBankInstallation interFace)
        {
            _interFace = interFace;
        }
        [HttpGet(APIRoutes.BankInstallation.GetAllRequests)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAllRequests()
        {
            var result = await _interFace.GetRequests(0);
            return Ok(result);
        }
        [HttpGet(APIRoutes.BankInstallation.GetERPBankInstallation)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAllActiveRequests()
        {
            var result = await _interFace.GetERPBankInstallation();
            return Ok(result);
        }

        [HttpGet(APIRoutes.BankInstallation.GetRequests)]
        public async Task<IActionResult> GetRequests()
        {
            var result = await _interFace.GetRequests(HttpContext.GetUserId());
            return Ok(result);
        }

        [HttpPost(APIRoutes.BankInstallation.CreateRequest)]
        public async Task<IActionResult> CreateRequest([FromBody] CreateBankInstallationRequest request)
        {
            var result = await _interFace.CreateRequest(HttpContext.GetUserId(),request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.BankInstallation.UpdateRequest)]
        public async Task<IActionResult> UpdateRequest([FromBody] UpdateBankInstallationRequest request)
        {
            var result = await _interFace.UpdateRequest(HttpContext.GetUserId(),request);
            return Ok(result);
        }


        [HttpPost(APIRoutes.BankInstallation.DeleteRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
           var result = await _interFace.DeleteRequest(id);
            return Ok(result);
        }
    }
}
