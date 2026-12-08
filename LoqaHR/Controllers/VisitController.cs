using LoqaHR.Dtos.Visit;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Visit;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class VisitController : Controller
    {
        private readonly IVisit _visit;


        public VisitController(IVisit visit)
        {
            _visit = visit;

        }


        [HttpPost(APIRoutes.Visit.Create)]
        public async Task<IActionResult> Create([FromForm] CreateVisitRequest request, IFormFile? file)
        {
            if (file == null) return BadRequest("Image is required");

            if (request.Latitude == null || request.Longitude == null) return BadRequest("Latitude & Longitude is required");

            if (request.ClientId == null) return BadRequest("ClientId is required");

            var result = await _visit.Create(HttpContext.GetUserId(), request, file);

            if (!result.IsSuccess) return BadRequest(result.Message);
            return Ok(result);
        }

    }
}
