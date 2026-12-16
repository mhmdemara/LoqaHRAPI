using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Attendance;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Attendance deductions / additions to payroll (HR only, salaries are confidential):
    /// pay codes (D365 transaction types and the salary items they are calculated on), rules on attendance events,
    /// and the monthly payroll generated from the approved timesheets and sent to D365.
    /// </summary>
    [Authorize(Roles = "admin,hr,superadmin")]
    [ApiController]
    public class AttendancePayrollController : BaseController
    {
        private readonly IAttendancePayrollService _service;

        public AttendancePayrollController(IAttendancePayrollService service)
        {
            _service = service;
        }

        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        // ---------------------------------------------------------- pay codes
        [HttpGet(APIRoutes.AttendancePayrollRoute.PayCodes)]
        public async Task<IActionResult> PayCodes() => Result(await _service.GetPayCodes());

        [HttpPost(APIRoutes.AttendancePayrollRoute.SavePayCode)]
        public async Task<IActionResult> SavePayCode([FromBody] SaveAttendancePayCode request) =>
            Result(await _service.SavePayCode(request, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.AttendancePayrollRoute.DeletePayCode)]
        public async Task<IActionResult> DeletePayCode([FromBody] int id) => Result(await _service.DeletePayCode(id));

        // ---------------------------------------------------------- rules
        [HttpGet(APIRoutes.AttendancePayrollRoute.Rules)]
        public async Task<IActionResult> Rules() => Result(await _service.GetRules());

        [HttpPost(APIRoutes.AttendancePayrollRoute.SaveRule)]
        public async Task<IActionResult> SaveRule([FromBody] SaveAttendancePayRule request) =>
            Result(await _service.SaveRule(request, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.AttendancePayrollRoute.DeleteRule)]
        public async Task<IActionResult> DeleteRule([FromBody] int id) => Result(await _service.DeleteRule(id));

        // ---------------------------------------------------------- monthly payroll
        /// <summary>?year=</summary>
        [HttpGet(APIRoutes.AttendancePayrollRoute.Runs)]
        public async Task<IActionResult> Runs([FromQuery] int? year) => Result(await _service.GetRuns(year));

        /// <summary>?id=</summary>
        [HttpGet(APIRoutes.AttendancePayrollRoute.Run)]
        public async Task<IActionResult> Run([FromQuery] int id) => Result(await _service.GetRun(id));

        /// <summary>?lineId=</summary>
        [HttpGet(APIRoutes.AttendancePayrollRoute.LineEvents)]
        public async Task<IActionResult> LineEvents([FromQuery] int lineId) => Result(await _service.GetLineEvents(lineId));

        [HttpPost(APIRoutes.AttendancePayrollRoute.Generate)]
        public async Task<IActionResult> Generate([FromBody] GenerateAttendancePayroll request) =>
            Result(await _service.Generate(request, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.AttendancePayrollRoute.UpdateLine)]
        public async Task<IActionResult> UpdateLine([FromBody] UpdateAttendancePayrollLine request) =>
            Result(await _service.UpdateLine(request, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.AttendancePayrollRoute.Approve)]
        public async Task<IActionResult> Approve([FromBody] AttendancePayrollRunAction request) =>
            Result(await _service.Approve(request?.Id ?? 0, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.AttendancePayrollRoute.Reopen)]
        public async Task<IActionResult> Reopen([FromBody] AttendancePayrollRunAction request) =>
            Result(await _service.Reopen(request?.Id ?? 0, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.AttendancePayrollRoute.DeleteRun)]
        public async Task<IActionResult> DeleteRun([FromBody] AttendancePayrollRunAction request) =>
            Result(await _service.DeleteRun(request?.Id ?? 0));

        [HttpPost(APIRoutes.AttendancePayrollRoute.Send)]
        public async Task<IActionResult> Send([FromBody] SendAttendancePayroll request) =>
            Result(await _service.Send(request, HttpContext.GetUserId()));
    }
}
