using DocumentFormat.OpenXml.Office2010.Excel;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Salaries;
using LoqaHR.Dtos.WorkerBank;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Salaries;
using LoqaHR.Services.TransferWorker;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [ApiController]
    [Authorize]
    public class SalariesController : BaseController
    {
        private readonly ISalaries _interFace;

        public SalariesController(ISalaries interFace)
        {
            _interFace = interFace;
        }

        [HttpGet(APIRoutes.Salary.GetAll)]
        public async Task<IActionResult> GetRequests()
        {
            var result = await _interFace.GetAll();
            return Ok(result);
        }

        [HttpPost(APIRoutes.Salary.GetUserSalaries)]
        public async Task<IActionResult> GetCurrentUser()
        {
            var result = await _interFace.GetSalaryList(HttpContext.GetUserId());
            return Ok(result);
        }

        [HttpPost(APIRoutes.Salary.CreateRequest)]
        public async Task<IActionResult> CreateRequest([FromBody] CreateSalaryDto request)
        {
            var result = await _interFace.CreateNew(HttpContext.GetUserId(),request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Salary.UpdateRequest)]
        public async Task<IActionResult> UpdateRequest([FromBody] UpdateSalaryDto request)
        {
            var result = await _interFace.UpdateRequest(HttpContext.GetUserId(),request);
            return Ok(result);
        }
        [HttpGet(APIRoutes.Salary.GetSalaryReport)]
        public async Task<IActionResult> GetSalaryReport()
        {
            var result = await _interFace.GetSalaryReport();
            return Ok(result);
        }


        [HttpPost(APIRoutes.Salary.SalaryCertificate)]
        public async Task<IActionResult> SalaryCertificate([FromBody] SalaryReportDto request)
        {
            var result = await _interFace.PrintSalaryReport(request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Salary.DeleteRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
           var result = await _interFace.DeleteRequest(id);
            return Ok(result);
        }
    }
}
