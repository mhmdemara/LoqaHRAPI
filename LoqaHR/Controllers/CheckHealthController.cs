using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CheckHealthController : ControllerBase
    {
        [HttpGet]
        public IActionResult Index()
        {
            return Ok("Working....");
        }
    }
}


