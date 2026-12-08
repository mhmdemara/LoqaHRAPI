using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Identity;
using LoqaHR.Dtos.Schedule;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Services.Schedule;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [ApiController]
    [Authorize]
    public class ShiftController : BaseController
    {
        private readonly AppDbContext _context;
        private readonly IScheduleManager ScheduleSrvs;
        
        public ShiftController(IScheduleManager _ScheduleSrvs,AppDbContext context)
        {
            _context = context;
            ScheduleSrvs = _ScheduleSrvs;
        }

        [HttpGet(APIRoutes.Calendar.GetRequests)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Index([FromQuery] ShiftFilter _serch)
        {
            var _result = await ScheduleSrvs.GetSchedules(_serch);
            return Ok(_result);
        }
        [HttpGet(APIRoutes.Calendar.GetTeamSchedule)]
        public async Task<IActionResult> GetByManagerID([FromQuery] ShiftFilter _serch)
        {
            _serch.ManagerId = HttpContext.GetUserId();
            var _result = await ScheduleSrvs.GetSchedules(_serch);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Calendar.GetByTeamManager)]
        public async Task<IActionResult> GetByTeamID([FromQuery] ShiftFilter _serch)
        {
            _serch.TeamManagerId = HttpContext.GetUserId();
            var _result = await ScheduleSrvs.GetSchedules(_serch);
            return Ok(_result);
        }

        [HttpGet(APIRoutes.Calendar.GetRequestByID)]
        public async Task<IActionResult> Details(int? id)
        {
            var _result = await ScheduleSrvs.GetScheduleDetailsById(id);
            return Ok(_result);
        }
        // POST: Schedule/Create


        [HttpPost(APIRoutes.Calendar.CreateRequest)]
        public async Task<IActionResult> Create(CreateScheduleRequest scheduleModel)
        {
            var _result =await ScheduleSrvs.CreateSchedule(scheduleModel);
            return Ok(_result);
        }


        [HttpPost(APIRoutes.Calendar.UpdateRequest)]
        public async Task<IActionResult> Edit(int id, UpdateScheduleRequest scheduleModel)
        {
            var _result = await ScheduleSrvs.UpdateRequest(id,scheduleModel);
            return Ok(_result);
        }


        [HttpPost(APIRoutes.Calendar.DeleteRequest)]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (_context.Schedules == null)
            {
                return BadRequest("Entity set 'AppDbContext.Schedules'  is null.");
            }
            var scheduleModel = await _context.Schedules.FindAsync(id);
            if (scheduleModel?.ShiftAssignmentId != null)
                return Ok(ResponseDTO.Error(ScheduleRepo.RotationManaged));
            if (scheduleModel != null)
            {
                _context.Schedules.Remove(scheduleModel);
            }

            await _context.SaveChangesAsync();
            var _result = ResponseDTO.Succeeded(_data: scheduleModel);
            return Ok(_result);
        }
    }
}
