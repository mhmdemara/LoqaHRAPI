using LoqaHR.Access.DbContext;
using LoqaHR.Dtos.ExitVisa;
using LoqaHR.Services.ExitVisa;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class ExitVisaController : BaseController
    {
        private readonly IExitVisa _ExitVisa;

        public ExitVisaController(IExitVisa ExitVisa)
        {
            _ExitVisa = ExitVisa;
        }

        [HttpGet(APIRoutes.ExitVisaRoute.GetAllVisaRequests)]
        [Authorize(Roles ="admin,hr")]
        public async Task<IActionResult> GetAllVisaRequests()
        {
           //var userId= HttpContext.GetUserId();
            var result = await _ExitVisa.GetExitVisaRequests(0);
            return Ok(result);
        }

        [HttpGet(APIRoutes.ExitVisaRoute.GetVisaRequests)]
        public async Task<IActionResult> GetExitVisaRequests()
        {
            var userId = HttpContext.GetUserId();
            var result = await _ExitVisa.GetExitVisaRequests(userId);
            return Ok(result);
        }

        [HttpGet(APIRoutes.ExitVisaRoute.GetRequestById)]
        public async Task<IActionResult> GetByID(int Id)
        {
            var userId = HttpContext.GetUserId();
            var result = await _ExitVisa.GetRequestById(Id,userId);
            return Ok(result);
        }

        [HttpPost(APIRoutes.ExitVisaRoute.CreateVisaRequest)]
        public async Task<IActionResult> CreateExitVisaRequest([FromBody] CreateExitVisaRequest request)
        {
            var result = await _ExitVisa.CreateExitVisaRequest(request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.ExitVisaRoute.UpdateVisaRequest)]
        public async Task<IActionResult> UpdateExitVisaRequest([FromBody] UpdateExitVisaRequest request)
        {
            var result = await _ExitVisa.UpdateExitVisaRequest(request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.ExitVisaRoute.DeleteVisaRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
           var result = await _ExitVisa.DeleteRequest(id);
            return Ok(result);
        }
    }
}
