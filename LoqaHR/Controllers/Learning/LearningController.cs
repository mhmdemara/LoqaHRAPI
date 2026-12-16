using LoqaHR.Access;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Learning;
using LoqaHR.Dtos.Learning;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Learning;
using LoqaHR.Services.Performance;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Learning &amp; development (phase 2): catalog, sessions, enrollments, attendance, mandatory learning plans,
    /// learning record, e-learning completions, licenses. Employees: the catalog, their requests and record;
    /// managers: their team; HR / admin: everything and the setup.
    /// </summary>
    [Authorize]
    [ApiController]
    public class LearningController : BaseController
    {
        private const string Hr = "admin,hr,superadmin";
        private readonly ILearningService _learning;
        private readonly ILearningPlanService _plans;
        private readonly ILearningRecordService _records;

        public LearningController(ILearningService learning, ILearningPlanService plans, ILearningRecordService records)
        {
            _learning = learning;
            _plans = plans;
            _records = records;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);
        private PerfCaller Caller => new(HttpContext.GetUserId(), IsHr);
        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        // ---------------------------------------------------------- catalog
        [HttpGet(APIRoutes.LearningRoute.Categories)]
        public async Task<IActionResult> Categories() => Result(await _learning.Categories());

        /// <summary>manage = HR view (inactive courses too).</summary>
        [HttpGet(APIRoutes.LearningRoute.Courses)]
        public async Task<IActionResult> Courses([FromQuery] bool manage, [FromQuery] string? search, [FromQuery] int? categoryId) =>
            Result(await _learning.Courses(Caller, manage, search, categoryId));

        [HttpGet(APIRoutes.LearningRoute.Course)]
        public async Task<IActionResult> Course([FromQuery] int id) => Result(await _learning.Course(id, Caller));

        [HttpPost(APIRoutes.LearningRoute.SaveCourse)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SaveCourse([FromBody] SaveCourseDto dto) => Result(await _learning.SaveCourse(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.LearningRoute.DeleteCourse)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> DeleteCourse([FromBody] int id) => Result(await _learning.DeleteCourse(id));

        // ---------------------------------------------------------- sessions
        [HttpGet(APIRoutes.LearningRoute.Sessions)]
        public async Task<IActionResult> Sessions([FromQuery] int? courseId, [FromQuery] bool upcomingOnly = true) =>
            Result(await _learning.Sessions(Caller, courseId, upcomingOnly));

        [HttpPost(APIRoutes.LearningRoute.SaveSession)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SaveSession([FromBody] LearningSaveSessionDto dto) => Result(await _learning.SaveSession(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.LearningRoute.CancelSession)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> CancelSession([FromBody] int id) => Result(await _learning.CancelSession(id, HttpContext.GetUserId()));

        [HttpGet(APIRoutes.LearningRoute.Roster)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Roster([FromQuery] int sessionId) => Result(await _learning.Roster(sessionId));

        [HttpPost(APIRoutes.LearningRoute.SaveAttendance)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SaveAttendance([FromBody] SaveAttendanceDto dto) => Result(await _learning.SaveAttendance(dto, HttpContext.GetUserId()));

        // ---------------------------------------------------------- enrollments
        [HttpPost(APIRoutes.LearningRoute.RequestEnrollment)]
        public async Task<IActionResult> RequestEnrollment([FromBody] EnrollRequestDto dto) => Result(await _learning.Request(dto, Caller));

        /// <summary>Manager (his team) or HR enrolls employees directly.</summary>
        [HttpPost(APIRoutes.LearningRoute.Enroll)]
        public async Task<IActionResult> Enroll([FromBody] EnrollPeopleDto dto) => Result(await _learning.Enroll(dto, Caller));

        [HttpPost(APIRoutes.LearningRoute.CancelEnrollment)]
        public async Task<IActionResult> CancelEnrollment([FromBody] int id) => Result(await _learning.CancelEnrollment(id, Caller));

        [HttpPost(APIRoutes.LearningRoute.CompleteSelfPaced)]
        public async Task<IActionResult> CompleteSelfPaced([FromBody] CompleteSelfPacedDto dto) => Result(await _learning.CompleteSelfPaced(dto, Caller));

        [HttpPost(APIRoutes.LearningRoute.Feedback)]
        public async Task<IActionResult> Feedback([FromBody] FeedbackDto dto) => Result(await _learning.Feedback(dto, Caller));

        /// <summary>team = my team (HR: everyone); otherwise mine.</summary>
        [HttpGet(APIRoutes.LearningRoute.Enrollments)]
        public async Task<IActionResult> Enrollments([FromQuery] bool team, [FromQuery] EnrollmentStatus? status, [FromQuery] string? search) =>
            Result(await _learning.Enrollments(Caller, team, status, search));

        [HttpGet(APIRoutes.LearningRoute.MyLearning)]
        public async Task<IActionResult> MyLearning() => Result(await _records.MyLearning(Caller));

        // ---------------------------------------------------------- learning record
        /// <summary>userId = one employee (himself, his manager, HR); none = my team (HR: everyone).</summary>
        [HttpGet(APIRoutes.LearningRoute.Records)]
        public async Task<IActionResult> Records([FromQuery] int? userId, [FromQuery] string? search, [FromQuery] int? year) =>
            Result(await _records.Records(Caller, userId, search, year));

        [HttpPost(APIRoutes.LearningRoute.SaveRecord)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SaveRecord([FromBody] SaveLearningRecordDto dto) => Result(await _records.SaveRecord(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.LearningRoute.DeleteRecord)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> DeleteRecord([FromBody] int id) => Result(await _records.DeleteRecord(id));

        [HttpGet(APIRoutes.LearningRoute.ImportTemplate)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> ImportTemplate() =>
            File(await _records.ImportTemplateAsync(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "learning-completions.xlsx");

        /// <summary>E-learning completions from the Excel template. apply = false: check only.</summary>
        [HttpPost(APIRoutes.LearningRoute.ImportCompletions)]
        [Authorize(Roles = Hr)]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> ImportCompletions(IFormFile file, [FromForm] bool apply = false)
        {
            if (file == null || file.Length == 0) return BadRequest(ResponseDTO.Error("Select the Excel file"));
            if (!file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)) return BadRequest(ResponseDTO.Error("Use the completions template (.xlsx)"));
            await using var s = file.OpenReadStream();
            using var ms = new MemoryStream();
            await s.CopyToAsync(ms);
            ms.Position = 0;
            var r = await _records.ImportFile(ms, apply, HttpContext.GetUserId());
            return r.IsSuccess || r.Data != null ? Ok(r) : BadRequest(r);
        }

        /// <summary>E-learning platform integration (signed in as an HR / integration user): completions as JSON.</summary>
        [HttpPost(APIRoutes.LearningRoute.ApiCompletions)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> ApiCompletions([FromBody] List<CompletionImportRowDto> rows, [FromQuery] bool apply = true) =>
            Result(await _records.ImportRows(rows, apply, HttpContext.GetUserId()));

        /// <summary>Professional licenses (employee documents of a license type). team = my team (HR: everyone).</summary>
        [HttpGet(APIRoutes.LearningRoute.Licenses)]
        public async Task<IActionResult> Licenses([FromQuery] bool team, [FromQuery] LicenseState? state, [FromQuery] string? search) =>
            Result(await _records.Licenses(Caller, team, state, search));

        // ---------------------------------------------------------- learning plans
        [HttpGet(APIRoutes.LearningRoute.Plans)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Plans() => Result(await _plans.Plans());

        [HttpPost(APIRoutes.LearningRoute.SavePlan)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SavePlan([FromBody] SaveLearningPlanDto dto) => Result(await _plans.SavePlan(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.LearningRoute.DeletePlan)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> DeletePlan([FromBody] int id) => Result(await _plans.DeletePlan(id));

        [HttpGet(APIRoutes.LearningRoute.Compliance)]
        public async Task<IActionResult> Compliance([FromQuery] int planId, [FromQuery] MandatoryStatus? status) =>
            Result(await _plans.Compliance(planId, Caller, status));

        [HttpGet(APIRoutes.LearningRoute.TeamMandatory)]
        public async Task<IActionResult> TeamMandatory([FromQuery] MandatoryStatus? status) => Result(await _plans.TeamMandatory(Caller, status));

        // ---------------------------------------------------------- dashboard
        [HttpGet(APIRoutes.LearningRoute.Summary)]
        public async Task<IActionResult> Summary() => Result(await _records.Summary(Caller));

        [HttpGet(APIRoutes.LearningRoute.TrainingNeeds)]
        public async Task<IActionResult> TrainingNeeds() => Result(await _records.TrainingNeeds(Caller));
    }
}
