using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Leave;
using LoqaHR.Dtos.SalaryCertificate;
using LoqaHR.Dtos.ViewModels;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Leave;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    [Authorize]
    [ApiController]
    public class LeaveController : BaseController
    {
        private readonly ILeave _leave;

        public LeaveController(ILeave leave)
        {
            _leave = leave;
        }

        [HttpGet(APIRoutes.Leave.GetLeaveTypes)]
        public async Task<IActionResult> GetLeaveTypes()
        {
            return Ok(await _leave.GetLeaveTypes());
        }


        [HttpGet(APIRoutes.Leave.GetAllLeaveRequests)]
        [Authorize(Roles = "admin,hr,HISAPI")]
        public async Task<IActionResult> GetAllLeaveRequests([FromQuery] LeaveFilter _serch)
        {
            var result = await _leave.GetLeaveRequests(0, _serch);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpGet(APIRoutes.Leave.GetVacationBalance)]
        [Authorize(Roles = "admin,hr,HISAPI")]
        public async Task<IActionResult> GetVacationBalance([FromQuery] LeaveFilter _serch)
        {
            var result = await _leave.GetVacationBalance(_serch);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }


        [HttpGet(APIRoutes.Leave.GetActiveLeaveERP)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetActiveLeaveERP()
        {
            var result = await _leave.GetActiveLeaveERP();

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpGet(APIRoutes.Leave.GetLeaveRequests)]
        public async Task<IActionResult> GetLeaveRequests([FromQuery] LeaveFilter _serch)
        {
            var result = await _leave.GetLeaveRequests(HttpContext.GetUserId(), _serch);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }


        [HttpGet(APIRoutes.Leave.GetLeaveByManager)]
        public async Task<IActionResult> GetLeaveByManager([FromQuery] LeaveFilter _serch)
        {
            _serch.ManagerId = HttpContext.GetUserId();
            var result = await _leave.GetLeaveRequests(0, _serch);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }


        [HttpPost(APIRoutes.Leave.CreateLeave)]
        public async Task<IActionResult> CreateLeave([FromBody] CreateLeaveRequestWithFile request)
        {
            try
            {
                var res = await _leave.CreateLeaveRequest(request);
                return Ok(res);
            }
            catch (Exception ex)
            {
                return BadRequest(ResponseDTO.Error($"{ex.Message} {ex.StackTrace}"));
            }

        }

        [HttpPost(APIRoutes.Leave.UpdateDeductedDays)]
        public async Task<IActionResult> UpdateDeductedDays([FromQuery] DateTime? _startDate)
        {
            var res = await _leave.UpdateLeaveWorkingDays(_startDate);
            return Ok(res);
        }

        [HttpPost(APIRoutes.Leave.CreateLeaveWithAttach)]
        public async Task<IActionResult> CreateLeaveWithAttach([FromForm] CreateLeaveRequestWithFile request)
        {
            try
            {
                var res = await _leave.CreateLeaveRequest(request);
                return Ok(res);
            }
            catch (Exception ex)
            {
                return BadRequest(ResponseDTO.Error($"{ex.Message} {ex.StackTrace}"));
            }

        }

        [HttpPost(APIRoutes.Leave.LeaveAdjustment)]
        public async Task<IActionResult> LeaveAdjustment(LeaveTrackerDto request)
        {
            try
            {
                var res = await _leave.CreateLeaveAdjustment(HttpContext.GetUserId(), request);
                return Ok(res);
            }
            catch (Exception ex)
            {
                return BadRequest(ResponseDTO.Error($"{ex.Message} {ex.StackTrace}"));
            }

        }



        [HttpGet(APIRoutes.Leave.GetActiveRequests)]
        public async Task<IActionResult> GetActiveRequests()
        {
            var result = await _leave.GetActiveRequests(HttpContext.GetUserId());

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpGet(APIRoutes.Leave.GetByID)]
        public async Task<IActionResult> GetByID(int id)
        {
            var result = await _leave.GetLeaveRequestById(id);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }


        [HttpGet(APIRoutes.Leave.GetLeaves)]
        public async Task<IActionResult> GetLeaves()
        {
            var result = await _leave.GetLeaveRequests(HttpContext.GetUserId(), null, DateTime.Today);

            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }
        //[HttpPost(APIRoutes.Leave.CreateLeaveRequest)]
        //public async Task<IActionResult> CreateLeaveRequest([FromBody] CreateLeaveRequest request)
        //{
        //    var result = await _leave.CreateLeaveRequest(HttpContext.GetUserId(), request);
        //    if (!result.IsSuccess)
        //        return BadRequest(result.Message);

        //    return Ok(result);
        //}

        [HttpPost(APIRoutes.Leave.UploadLeaveDocument)]
        public async Task<IActionResult> UploadDocument(IFormFile file)
        {
            var userId = HttpContext.GetUserId();



            var lastRequestId = await _leave.GetLastRequestId(userId);

            if (lastRequestId == null)
                BadRequest("No recent request found");


            try
            {
                var document = await _leave.UploadDocuments(file);

                await _leave.UpdateDocument(lastRequestId.Value, document);

                var _result = ResponseDTO.Succeeded("Document added");
                return Ok(_result);
            }
            catch (Exception)
            {
                return BadRequest("Something went wrong!");
            }
        }

        [HttpPost(APIRoutes.Leave.CancelLeaveRequest)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> CancelLeaveRequest([FromBody] RequestId rec)
        {
            var result = await _leave.CancelLeaveDays(rec.Id);
            if (!result.IsSuccess)
                return BadRequest(result.Message);

            return Ok(result);
        }

        [HttpPost(APIRoutes.Leave.DeleteLeaveRequest)]
        public async Task<IActionResult> DeleteRequest([FromBody] int id)
        {
            var _result = await _leave.DeleteRequest(id);
            return Ok(_result);
        }
    }
}
