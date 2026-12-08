using LoqaHR.ERPIntegration.Interfaces;
using LoqaHR.Core.Services.Notification;
using LoqaHR.Access.DbContext;
using LoqaHR.Services.Attendance;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ERPDataController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IERPSrvs RequestSrvs;

        public ERPDataController(AppDbContext context, IERPSrvs _RequestSrvs)
        {
            _context = context;
            RequestSrvs = _RequestSrvs;
        }

        [HttpGet("GetWorkerDimensionData")]
        public async Task<IActionResult> GetWorkerDimensionData()
        {
            var _result = await RequestSrvs.GetWorkerDimensionData("ussi");
            return Ok(_result);
        }

        [HttpGet("GetAttendanceHistory")]
        public async Task<IActionResult> GetAttendanceHistory()
        {
            var _result = await RequestSrvs.GetAttendanceHistory("ussi");
            return Ok(_result);
        }
    }
}
