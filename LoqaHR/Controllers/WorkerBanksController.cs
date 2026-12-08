using LoqaHR.Dtos.Response;
using LoqaHR.Dtos.WorkerBank;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.WorkerBank;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [ApiController]
    [Authorize]
    public class WorkerBanksController : BaseController
    {
        private readonly IWorkerBank _interFace;

        public WorkerBanksController(IWorkerBank interFace)
        {
            _interFace = interFace;
        }

        [HttpGet(APIRoutes.WorkerBank.GetRequests)]
        public async Task<IActionResult> GetRequests()
        {
            var result = await _interFace.GetRequests(HttpContext.GetUserId());
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerBank.CreateRequest)]
        public async Task<IActionResult> CreateRequest([FromBody] CreateWorkerBankRequest request)
        {
            //var result = await _interFace.CreateRequest(HttpContext.GetUserId(),request);
            var result = ResponseDTO.ErrorData("Can not Create from here");
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerBank.CreateBankFromERP)]
        public async Task<IActionResult> CreateBankFromERP([FromBody] CreateBankForUser request)
        {
            var result = await _interFace.CreateRequest(request.EmployeeId, request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerBank.UpdateRequest)]
        public async Task<IActionResult> UpdateRequest([FromBody] UpdateWorkerBankRequest request)
        {
            var result = await _interFace.UpdateRequest(HttpContext.GetUserId(),request);
            return Ok(result);
        }


        [HttpPost(APIRoutes.WorkerBank.DeleteRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
           var result = await _interFace.DeleteRequest(id);
            return Ok(result);
        }
    }
}
