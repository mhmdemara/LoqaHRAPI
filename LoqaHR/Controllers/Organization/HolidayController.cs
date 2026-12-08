using LoqaHR.Dtos.Organization;
using LoqaHR.Services.Organization;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>Official holidays: not counted as leave days (LeaveRepo) and shown in the calendar.</summary>
    [Authorize]
    [ApiController]
    public class HolidayController : BaseController
    {
        private readonly IOrganizationService _org;

        public HolidayController(IOrganizationService org)
        {
            _org = org;
        }

        /// <summary>?year=2027 (optional)</summary>
        [HttpGet(APIRoutes.HolidayRoute.GetAll)]
        public async Task<IActionResult> GetAll([FromQuery] int? year)
        {
            var result = await _org.GetHolidays(year);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.HolidayRoute.Create)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Create([FromBody] CreateHoliday request)
        {
            var result = await _org.CreateHoliday(request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.HolidayRoute.Update)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Update([FromBody] UpdateHoliday request)
        {
            var result = await _org.UpdateHoliday(request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.HolidayRoute.Delete)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Delete([FromBody] int id)
        {
            var result = await _org.DeleteHoliday(id);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }
}
