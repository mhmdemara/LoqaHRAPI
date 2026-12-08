using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.LeaveJour;
using LoqaHR.Dtos.SalaryCertificate;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Leave;
using LoqaHR.Services.LeaveJours;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class LeaveJoursController : BaseController
    {
        private readonly ILeaveJourSrvs _leave;
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public LeaveJoursController(ILeaveJourSrvs leave,
            AppDbContext context,
            IWebHostEnvironment webHostEnvironment)
        {
            _leave = leave;
            _db = context;
            _webHostEnvironment = webHostEnvironment;
        }

        [HttpGet(APIRoutes.LeaveJours.GetRecs)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAllLeaveRequests([FromQuery] LeaveFilter _serch)
        {
            var result = await _leave.GetAll(_serch);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }


        [HttpGet(APIRoutes.LeaveJours.GetRecById)]
        public async Task<IActionResult> GetLeaveRequests([FromQuery] int reqId)
        {
            var result = await _leave.GetById(reqId);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.LeaveJours.CreateRec)]
        public async Task<IActionResult> CreateLeave([FromBody] CreateLeaveJourDto request)
        {
            try
            {
                var res = await _leave.CreateRec(request);
                return Ok(res);
            }
            catch (Exception ex)
            {
                return BadRequest(ResponseDTO.Error($"{ex.Message} {ex.StackTrace}"));
            }

        }

        [HttpPost(APIRoutes.LeaveJours.UpdateRec)]
        public async Task<IActionResult> UpdateDeductedDays(int RecId ,[FromBody] UpdateLeaveJourDto _rec)
        {
            var res = await _leave.UpdateRec(RecId,_rec);
            return Ok(res);
        }

        [HttpPost(APIRoutes.LeaveJours.PostRec)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> PostRequest([FromBody] RequestId rec)
        {
            var result = await _leave.PostRec(rec.Id);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.LeaveJours.DeleteRec)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            var _result = await _leave.DeleteRec(id);
            return Ok(_result);
        }
    }
}
