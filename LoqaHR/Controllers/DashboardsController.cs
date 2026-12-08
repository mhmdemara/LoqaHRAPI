using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Account;
using LoqaHR.Services.Dashboard;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Schedule;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class DashboardsController : BaseController
    {
        private readonly IScheduleManager _schedule;
        private readonly IUser _userRepo;

        public DashboardsController(
            IScheduleManager scheduleManager,
            IUser userRepo)
        {

            _schedule = scheduleManager;
            _userRepo = userRepo;
        }

        [HttpGet(APIRoutes.Dashboard.GetHomeAPI)]
        public async Task<IActionResult> GetHomeAPI()
        {
            var _result = await _userRepo.GetHomeAPI();
            return Ok(_result);
        }

    }
}
