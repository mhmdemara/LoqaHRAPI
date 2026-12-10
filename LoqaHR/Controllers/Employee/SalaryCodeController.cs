using LoqaHR.Dtos.Employee;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Employee;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Salary codes setup (basic salary, housing, transport…), used in the salary details of contracts.
    /// Only admin / hr can read or change them (salaries are confidential).
    /// </summary>
    [Authorize(Roles = "admin,hr")]
    [ApiController]
    public class SalaryCodeController : BaseController
    {
        private readonly ISalaryCode _service;

        public SalaryCodeController(ISalaryCode service)
        {
            _service = service;
        }

        [HttpGet(APIRoutes.SalaryCodeRoute.GetAll)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _service.GetAll();
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpGet(APIRoutes.SalaryCodeRoute.GetByID)]
        public async Task<IActionResult> GetByID(int id)
        {
            var result = await _service.GetByID(id);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost(APIRoutes.SalaryCodeRoute.CreateNew)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> CreateNew([FromBody] CreateSalaryCode request)
        {
            var result = await _service.CreateNew(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost(APIRoutes.SalaryCodeRoute.Update)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Update([FromBody] UpdateSalaryCode request)
        {
            var result = await _service.UpdateRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }

        [HttpPost(APIRoutes.SalaryCodeRoute.Delete)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Delete([FromBody] int id)
        {
            var result = await _service.DeleteRequest(id);
            if (!result.IsSuccess)
                return BadRequest(result);

            return Ok(result);
        }
    }
}
