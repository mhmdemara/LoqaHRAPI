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
        private readonly MyTeamTodayService _myTeam;

        public DashboardsController(
            IScheduleManager scheduleManager,
            IUser userRepo,
            MyTeamTodayService myTeam)
        {
            _myTeam = myTeam;

            _schedule = scheduleManager;
            _userRepo = userRepo;
        }

        [HttpGet(APIRoutes.Dashboard.GetHomeAPI)]
        public async Task<IActionResult> GetHomeAPI()
        {
            var _result = await _userRepo.GetHomeAPI();
            return Ok(_result);
        }

        /// <summary>The signed-in manager's team today (every level under him; directOnly: direct reports) + upcoming leaves.</summary>
        [HttpGet(APIRoutes.Dashboard.MyTeamToday)]
        public async Task<IActionResult> MyTeamToday([FromQuery] bool directOnly = false)
            => Ok(await _myTeam.GetAsync(HttpContext.GetUserId(), directOnly));

    }
}
