using DocumentFormat.OpenXml.Office2010.Excel;
using LoqaHR.Access.DbContext;
using LoqaHR.Dtos.Travel;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Travel;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class TravelController : BaseController
    {
        private readonly ITravel _Travel;

        public TravelController(ITravel Travel)
        {
            _Travel = Travel;
        }

        [HttpGet(APIRoutes.Travel.GetTravelTypes)]
        public async Task<IActionResult> GetTravelTypes()
        {
            return Ok(await _Travel.GetTravelTypes());
        }

        [HttpGet(APIRoutes.Travel.GetAllTravelRequests)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAllTravelRequests([FromQuery] TravelFilter _serch = null)
        {
            var result = await _Travel.GetTravelRequests(0, _serch);
            return Ok(result);
        }


        [HttpGet(APIRoutes.Travel.GetERPTravelRequests)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetERPTravelRequests()
        {
            var result = await _Travel.GetERPTravelRequests();
            return Ok(result);
        }

        [HttpGet(APIRoutes.Travel.GetTravelRequests)]
        public async Task<IActionResult> GetTravelRequests()
        {
            var result = await _Travel.GetTravelRequests(HttpContext.GetUserId());
            return Ok(result);
        }

        [HttpGet(APIRoutes.Travel.GetById)]
        public async Task<IActionResult> GetByID(int id)
        {
            var userId = HttpContext.GetUserId();
            var result = await _Travel.GetRequestById(id, userId);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Travel.CreateTravelRequest)]
        public async Task<IActionResult> CreateTravelRequest([FromBody] CreateTravelRequest request)
        {
            var result = await _Travel.CreateTravelRequest(request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Travel.UpdateTravelRequest)]
        public async Task<IActionResult> UpdateTravelRequest([FromBody] UpdateTravelRequest request)
        {
            var result = await _Travel.UpdateTravelRequest(request);
            return Ok(result);
        }

        [HttpPost(APIRoutes.Travel.DeleteTravelRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            var result = await _Travel.DeleteRequest(id);
            return Ok(result);
        }
    }
}
