using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.HRModels;
using LoqaHR.Dtos.WorkerCertificate;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.WorkerCertificate;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class HRMWorkerCertificateController : BaseController
    {
        private readonly IWorkerCertificate _Srvc;

        public HRMWorkerCertificateController(IWorkerCertificate Srvc)
        {
            _Srvc = Srvc;
        }


        [HttpGet(APIRoutes.WorkerCertificate.GetWorkerCertificate)]
        [ProducesResponseType(typeof(ResponseListDTO<WorkerCertificateRequestDto>), 200)]
        public async Task<IActionResult> GetWorkerCertificate()
        {
            var _result = await _Srvc.GetWorkerCertificateRequests(HttpContext.GetUserId());
            return Ok(_result);
        }
        [HttpGet(APIRoutes.WorkerCertificate.GetCertificateType)]
        [ProducesResponseType(typeof(ResponseListDTO<HRMCertificateTypeModel>), 200)]
        public async Task<IActionResult> GetCertificate()
        {
            var _result = await _Srvc.GetCertificateType();
            return Ok(_result);
        }
        [HttpPost(APIRoutes.WorkerCertificate.CreateWorkerCertificate)]
        [ProducesResponseType(typeof(ResponseDTO), 200)]
        public async Task<IActionResult> CreateSkillsRequest([FromBody] CreateWorkerCertificateRequest request)
        {
            var result = await _Srvc.CreateWorkerCertificateRequest(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerCertificate.UpdateWorkerCertificate)]
        [ProducesResponseType(typeof(ResponseDTO), 200)]
        public async Task<IActionResult> UpdateSkillsRequest([FromBody] UpdateWorkerCertificateRequest request)
        {
            var result = await _Srvc.UpdateWorkerCertificateRequest(HttpContext.GetUserId(), request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.WorkerCertificate.DeleteWorkerCertificate)]
        [ProducesResponseType(typeof(ResponseDTO), 200)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
           var result = await _Srvc.DeleteRequest(id);
            return Ok(result);
        }
    }
}
