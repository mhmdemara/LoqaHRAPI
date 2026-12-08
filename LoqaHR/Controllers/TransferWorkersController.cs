using LoqaHR.Dtos.WorkerBank;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.TransferWorker;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [ApiController]
    [Authorize]
    public class TransferWorkersController : BaseController
    {
        private readonly ITransferWorker _interFace;

        public TransferWorkersController(ITransferWorker interFace)
        {
            _interFace = interFace;
        }

        [HttpGet(APIRoutes.TransferWorker.GetAll)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAll()
        {
            var result = await _interFace.GetRequests(0);
            return Ok(result);
        }


        [HttpGet(APIRoutes.TransferWorker.GetRequests)]
        public async Task<IActionResult> GetRequests()
        {
            var result = await _interFace.GetRequests(HttpContext.GetUserId());
            return Ok(result);
        }

        [HttpGet(APIRoutes.TransferWorker.GetRequestById)]
        public async Task<IActionResult> GetByID(int Id)
        {
            var userId = HttpContext.GetUserId();
            var result = await _interFace.GetRequestById(Id, 0);
            return Ok(result);
        }

        [HttpPost(APIRoutes.TransferWorker.GetCurrentUser)]
        public async Task<IActionResult> GetCurrentUser(int UserID)
        {
            var result = await _interFace.GetLastRequestByUser(UserID);
            return Ok(result);
        }

        [HttpPost(APIRoutes.TransferWorker.CreateRequest)]
        public async Task<IActionResult> CreateRequest([FromBody] CreateTransferWorkerRequest request)
        {
            var result = await _interFace.CreateRequest(HttpContext.GetUserId(),request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.TransferWorker.UpdateRequest)]
        public async Task<IActionResult> UpdateRequest([FromBody] UpdateTransferWorkerRequest request)
        {
            var result = await _interFace.UpdateRequest(HttpContext.GetUserId(),request);
            return Ok(result);
        }


        [HttpPost(APIRoutes.TransferWorker.DeleteRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
           var result = await _interFace.DeleteRequest(id);
            return Ok(result);
        }
    }
}
