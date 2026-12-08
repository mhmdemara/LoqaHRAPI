using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.SalaryCertificate;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.SalaryCertificate;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class EmploymentCertificateController : BaseController
    {
        private readonly ISalaryCertificate _Srvs;

        public EmploymentCertificateController(ISalaryCertificate Srvs)
        {
            _Srvs = Srvs;
        }
        [HttpGet(APIRoutes.EmploymentCertificateRoute.GetAllByAdmin)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAllByAdmin()
        {
            var result = await _Srvs.GetAll(0);
            return Ok(result);
        }

        [HttpGet(APIRoutes.EmploymentCertificateRoute.GetAll)]
        public async Task<IActionResult> GetAll()
        {
            var userId = HttpContext.GetUserId();
            var result = await _Srvs.GetAll(userId);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }
        [HttpGet(APIRoutes.EmploymentCertificateRoute.GetPendding)]
        public async Task<IActionResult> GetPendding()
        {
            var result = await _Srvs.GetPendding();
            return Ok(result);
        }

        [HttpGet(APIRoutes.EmploymentCertificateRoute.SendToERP)]
        public async Task<IActionResult> SendToERP()
        {
            var result = await _Srvs.SendToERP();

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }


        [HttpGet(APIRoutes.EmploymentCertificateRoute.GetLetterType)]
        public async Task<IActionResult> GetLetterType()
        {
            var result = await _Srvs.GetLetterType();

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }
        [HttpPost(APIRoutes.EmploymentCertificateRoute.CreateNew)]
        public async Task<IActionResult> CreateNew([FromBody] CreateSalaryCertificate request)
        {
            var result = await _Srvs.CreateNew(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.EmploymentCertificateRoute.Update)]
        public async Task<IActionResult> UpdatePermissionRequest([FromBody] UpdateSalaryCertificate request)
        {
            var result = await _Srvs.UpdateRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.EmploymentCertificateRoute.Delete)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            await _Srvs.DeleteRequest(id);
            var _result = ResponseDTO.Succeeded("Deleted");
            return Ok(_result);
        }
    }
}
