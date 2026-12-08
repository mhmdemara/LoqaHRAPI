using LoqaHR.Access;
using LoqaHR.Dtos.Attendance;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Shift templates, rotations and the employees on them (HR), and the roster (HR: everyone, manager: own team).
    /// A rotation writes week schedules that check-in, reports and timesheets already use.
    /// </summary>
    [Authorize]
    [ApiController]
    public class ShiftRotationController : BaseController
    {
        private readonly IShiftRotationService _service;

        public ShiftRotationController(IShiftRotationService service)
        {
            _service = service;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);

        private IActionResult Result(LoqaHR.Access.Dtos.ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        // ---------------------------------------------------------- templates
        [HttpGet(APIRoutes.ShiftRotationRoute.Templates)]
        public async Task<IActionResult> Templates() => Result(await _service.GetTemplates());

        [HttpPost(APIRoutes.ShiftRotationRoute.SaveTemplate)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> SaveTemplate([FromBody] SaveShiftTemplate request) => Result(await _service.SaveTemplate(request));

        [HttpPost(APIRoutes.ShiftRotationRoute.DeleteTemplate)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> DeleteTemplate([FromBody] int id) => Result(await _service.DeleteTemplate(id));

        // ---------------------------------------------------------- rotations
        [HttpGet(APIRoutes.ShiftRotationRoute.Rotations)]
        public async Task<IActionResult> Rotations() => Result(await _service.GetRotations());

        [HttpPost(APIRoutes.ShiftRotationRoute.SaveRotation)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> SaveRotation([FromBody] SaveShiftRotation request) => Result(await _service.SaveRotation(request));

        [HttpPost(APIRoutes.ShiftRotationRoute.DeleteRotation)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> DeleteRotation([FromBody] int id) => Result(await _service.DeleteRotation(id));

        // ---------------------------------------------------------- assignments
        /// <summary>?rotationId=&amp;userId=&amp;activeOnly=true</summary>
        [HttpGet(APIRoutes.ShiftRotationRoute.Assignments)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Assignments([FromQuery] int? rotationId, [FromQuery] int? userId, [FromQuery] bool activeOnly = true) =>
            Result(await _service.GetAssignments(rotationId, userId, activeOnly));

        [HttpPost(APIRoutes.ShiftRotationRoute.SaveAssignment)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> SaveAssignment([FromBody] SaveShiftAssignment request) =>
            Result(await _service.SaveAssignment(request, HttpContext.GetUserId()));

        /// <summary>body: { id, endDate: "yyyy-MM-dd" } (empty = today)</summary>
        [HttpPost(APIRoutes.ShiftRotationRoute.EndAssignment)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> EndAssignment([FromBody] EndAssignmentRequest request) =>
            Result(await _service.EndAssignment(request?.Id ?? 0, request?.EndDate, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.ShiftRotationRoute.DeleteAssignment)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> DeleteAssignment([FromBody] int id) => Result(await _service.DeleteAssignment(id, HttpContext.GetUserId()));

        // ---------------------------------------------------------- roster
        /// <summary>?from=yyyy-MM-dd&amp;to=yyyy-MM-dd&amp;departmentCode=&amp;rotationId= (at most 62 days)</summary>
        [HttpGet(APIRoutes.ShiftRotationRoute.Roster)]
        public async Task<IActionResult> Roster([FromQuery] string? from, [FromQuery] string? to, [FromQuery] string? departmentCode, [FromQuery] int? rotationId) =>
            Result(await _service.GetRoster(HttpContext.GetUserId(), IsHr, from, to, departmentCode, rotationId));

        public class EndAssignmentRequest
        {
            public int Id { get; set; }
            public string? EndDate { get; set; }
        }
    }
}
