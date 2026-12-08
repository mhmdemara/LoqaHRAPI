using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Loan;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Loan;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class LoanController : BaseController
    {
        private readonly ILoan _SrvLoan;

        public LoanController(ILoan leave)
        {
            _SrvLoan = leave;
        }

        [HttpGet(APIRoutes.Loan.GetLoanTypes)]
       // [ProducesResponseType(typeof(ResponseDTO<LoanTypeDto>), 200)]
        public async Task<IActionResult> GetLoanTypes()
        {
            var result = await _SrvLoan.GetLoanTypes();
            return Ok(result);
        }

        [HttpGet(APIRoutes.Loan.GetLoanRequests)]
       // [ProducesResponseType(typeof(ResponseDTO<LoanRequestDTO>), 200)]
        public async Task<IActionResult> GetLoanRequests()
        {
            var result = await _SrvLoan.GetLoanRequests(HttpContext.GetUserId());

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.Loan.CreateLoanRequest)]
       // [ProducesResponseType(typeof(ResponseDTO), 200)]
        public async Task<IActionResult> CreateLoanRequest([FromBody] CreateLoanRequest request)
        {
            var result = await _SrvLoan.CreateLoanRequest(HttpContext.GetUserId(), request);
            if (!result.IsSuccess)
                return BadRequest(result.Message);
            return Ok(result);
        }


        [HttpPost(APIRoutes.Loan.DeleteLoanRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            await _SrvLoan.DeleteRequest(id);

            var _result = ResponseDTO.Succeeded("Deleted");
            return Ok(_result);
        }
    }
}
