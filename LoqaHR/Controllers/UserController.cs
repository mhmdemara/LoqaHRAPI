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
    public class UserController : BaseController
    {
        private readonly IScheduleManager _schedule;
        private readonly IUser _userRepo;

        public UserController(
            IScheduleManager scheduleManager,
            IUser userRepo)
        {

            _schedule = scheduleManager;
            _userRepo = userRepo;
        }

        [HttpGet(APIRoutes.User.GetAllDDL)]
        public async Task<IActionResult> GetAllUsersDDL()
        {
            var _result = await _userRepo.GetAllUsersDDL();
            return Ok(_result);
        }

        [HttpPost(APIRoutes.User.ChangeAppColor)]
        public async Task<IActionResult> ChangeAppColor([FromBody] ColorRequest request)
        {
            var result = await _userRepo.UpdateAppColor(HttpContext.GetUserId(), request);
            return Ok(result);
        }
        [HttpGet(APIRoutes.User.GetDashboardData)]
        public async Task<IActionResult> GetDashboardData()
        {
            var result = await _userRepo.GetDashboardData(HttpContext.GetUserId());
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }


        /*  [HttpGet(APIRoutes.Attendance.StatusChecking)]
          public async Task<IActionResult> StatusChecking()
          {

              var attendanceStatus = await _attendance.GetAttendanceStatus(HttpContext.GetUserId());
              return Ok(attendanceStatus);
          }*/


        [HttpGet(APIRoutes.Attendance.GetSchedule)]
        public async Task<IActionResult> GetSchedule()
        {
            var result = await _schedule.GetUserSchedule(HttpContext.GetUserId());

            var _result = ResponseDTO.Succeeded("Done", result);
            return Ok(_result);
        }
    }
}
