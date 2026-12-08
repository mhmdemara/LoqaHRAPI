using LoqaHR.Services.Extensions;
using LoqaHR.Services.ReviewBalances;
using LoqaHR.Services.Salaries;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class ReviewEmpTransController : BaseController
    {
        private readonly IReviewBalances _review;
        private readonly ISalaries _interFace;
        public ReviewEmpTransController(IReviewBalances review , ISalaries interFace)
        {
            _review = review;
            _interFace = interFace;
        }

        [HttpGet(APIRoutes.Review.GetSalaryList)]
        public async Task<IActionResult> GetSalaryList()
        {
            var _result = await _interFace.GetSalaryList(HttpContext.GetUserId());
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Review.GetSalaryDetails)]
        public async Task<IActionResult> GetSalaryDetails(string SalaryCodeID)
        {
            var _result = await _interFace.GetSalaryDetails(HttpContext.GetUserId(), SalaryCodeID);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Review.GetEOSBalance)]
        public async Task<IActionResult> GetEOSBalance()
        {
            var _result = await _review.GetEOSBalance(HttpContext.GetUserId());
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Review.GetVacationBalance)]
        public async Task<IActionResult> GetVacationBalance()
        {
            var _result = await _review.GetVacationBalance(HttpContext.GetUserId());
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Review.MainDashboard)]
        public async Task<IActionResult> GetMainDashboard()
        {
            var _result = await _review.GetMainDashboard(HttpContext.GetUserId());
            return Ok(_result);
        }

    }
}
