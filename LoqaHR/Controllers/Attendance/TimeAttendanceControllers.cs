using LoqaHR.Access;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Dtos.Attendance;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>Punch corrections (missing / wrong check-in or check-out), approved through the workflow.</summary>
    [Authorize]
    [ApiController]
    public class AttendanceCorrectionController : BaseController
    {
        private readonly IAttendanceCorrectionService _service;

        public AttendanceCorrectionController(IAttendanceCorrectionService service)
        {
            _service = service;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);

        [HttpGet(APIRoutes.AttendanceCorrectionRoute.GetMine)]
        public async Task<IActionResult> GetMine()
        {
            var result = await _service.GetMine(HttpContext.GetUserId());
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        /// <summary>?userId=&amp;status=&amp;from=yyyy-MM-dd&amp;to=yyyy-MM-dd</summary>
        [HttpGet(APIRoutes.AttendanceCorrectionRoute.GetAll)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAll([FromQuery] int? userId, [FromQuery] RequestStatus? status, [FromQuery] string? from, [FromQuery] string? to)
        {
            var result = await _service.GetAll(userId, status, from, to);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpGet(APIRoutes.AttendanceCorrectionRoute.GetById)]
        public async Task<IActionResult> GetById([FromQuery] int id)
        {
            var result = await _service.GetById(id, HttpContext.GetUserId(), IsHr);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.AttendanceCorrectionRoute.Create)]
        public async Task<IActionResult> Create([FromBody] CreateAttendanceCorrection request)
        {
            var result = await _service.Create(request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        /// <summary>Cancels a pending request (also cancels its workflow).</summary>
        [HttpPost(APIRoutes.AttendanceCorrectionRoute.Delete)]
        public async Task<IActionResult> Delete([FromBody] int id)
        {
            var result = await _service.Cancel(id, HttpContext.GetUserId(), IsHr);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }

    /// <summary>Overtime and on-call requests, approved through the workflow.</summary>
    [Authorize]
    [ApiController]
    public class OvertimeController : BaseController
    {
        private readonly IOvertimeRequestService _service;

        public OvertimeController(IOvertimeRequestService service)
        {
            _service = service;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);

        [HttpGet(APIRoutes.OvertimeRoute.GetMine)]
        public async Task<IActionResult> GetMine()
        {
            var result = await _service.GetMine(HttpContext.GetUserId());
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        /// <summary>?userId=&amp;status=&amp;kind=&amp;from=yyyy-MM-dd&amp;to=yyyy-MM-dd</summary>
        [HttpGet(APIRoutes.OvertimeRoute.GetAll)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> GetAll([FromQuery] int? userId, [FromQuery] RequestStatus? status, [FromQuery] OvertimeKind? kind,
            [FromQuery] string? from, [FromQuery] string? to)
        {
            var result = await _service.GetAll(userId, status, kind, from, to);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpGet(APIRoutes.OvertimeRoute.GetById)]
        public async Task<IActionResult> GetById([FromQuery] int id)
        {
            var result = await _service.GetById(id, HttpContext.GetUserId(), IsHr);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.OvertimeRoute.Create)]
        public async Task<IActionResult> Create([FromBody] CreateOvertimeRequest request)
        {
            var result = await _service.Create(request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.OvertimeRoute.Delete)]
        public async Task<IActionResult> Delete([FromBody] int id)
        {
            var result = await _service.Cancel(id, HttpContext.GetUserId(), IsHr);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }

    /// <summary>Monthly timesheets: my month, my team (direct reports, or everyone for HR), approval.</summary>
    [Authorize]
    [ApiController]
    public class TimesheetController : BaseController
    {
        private readonly ITimesheetService _service;

        public TimesheetController(ITimesheetService service)
        {
            _service = service;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);

        [HttpGet(APIRoutes.TimesheetRoute.Mine)]
        public async Task<IActionResult> Mine([FromQuery] int year, [FromQuery] int month)
        {
            var result = await _service.GetMine(HttpContext.GetUserId(), year, month);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        /// <summary>?year=&amp;month=&amp;departmentCode=&amp;status=Open|Approved|Rejected</summary>
        [HttpGet(APIRoutes.TimesheetRoute.Team)]
        public async Task<IActionResult> Team([FromQuery] int year, [FromQuery] int month, [FromQuery] string? departmentCode, [FromQuery] string? status)
        {
            var result = await _service.GetTeam(HttpContext.GetUserId(), IsHr, year, month, departmentCode, status);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpGet(APIRoutes.TimesheetRoute.Employee)]
        public async Task<IActionResult> Employee([FromQuery] int userId, [FromQuery] int year, [FromQuery] int month)
        {
            var result = await _service.GetEmployee(HttpContext.GetUserId(), IsHr, userId, year, month);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.TimesheetRoute.Approve)]
        public async Task<IActionResult> Approve([FromBody] TimesheetDecisionDto request)
        {
            var result = await _service.Decide(HttpContext.GetUserId(), IsHr, request, RequestStatus.Approved);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.TimesheetRoute.Reject)]
        public async Task<IActionResult> Reject([FromBody] TimesheetDecisionDto request)
        {
            var result = await _service.Decide(HttpContext.GetUserId(), IsHr, request, RequestStatus.Rejected);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }

        [HttpPost(APIRoutes.TimesheetRoute.Reopen)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Reopen([FromBody] TimesheetDecisionDto request)
        {
            var result = await _service.Reopen(HttpContext.GetUserId(), IsHr, request);
            return result.IsSuccess ? Ok(result) : BadRequest(result);
        }
    }
}
