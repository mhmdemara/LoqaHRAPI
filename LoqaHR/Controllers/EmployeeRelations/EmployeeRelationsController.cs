using LoqaHR.Access;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.EmployeeRelations;
using LoqaHR.Dtos.EmployeeRelations;
using LoqaHR.Services.EmployeeRelations;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Performance;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Employee relations (phase 2): violations list, disciplinary cases and investigations, penalties,
    /// appeals, payroll deductions, complaints, policies to acknowledge, official letters and the internal
    /// e-signature. HR / admin: everything; investigators: their cases; managers: report and follow their
    /// reports and the team's active penalties; employees: their own page.
    /// </summary>
    [Authorize]
    [ApiController]
    public class EmployeeRelationsController : BaseController
    {
        private const string Hr = "admin,hr,superadmin";
        private readonly IErSetupService _setup;
        private readonly IErCaseService _cases;
        private readonly IErPenaltyService _penalties;
        private readonly IErComplaintService _complaints;
        private readonly IErPolicyService _policies;
        private readonly IErLetterService _letters;

        public EmployeeRelationsController(IErSetupService setup, IErCaseService cases, IErPenaltyService penalties, IErComplaintService complaints,
            IErPolicyService policies, IErLetterService letters)
        {
            _setup = setup;
            _cases = cases;
            _penalties = penalties;
            _complaints = complaints;
            _policies = policies;
            _letters = letters;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);
        private int Me => HttpContext.GetUserId();
        private PerfCaller Caller => new(Me, IsHr);
        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        [HttpGet(APIRoutes.EmployeeRelationsRoute.Summary)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Summary() => Result(await _cases.Summary());

        // ---------------------------------------------------------- setup
        /// <summary>all = inactive too (HR setup); otherwise the active list (managers reporting).</summary>
        [HttpGet(APIRoutes.EmployeeRelationsRoute.Violations)]
        public async Task<IActionResult> Violations([FromQuery] bool all) => Result(await _setup.Violations(all && IsHr));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.SaveViolation)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SaveViolation([FromBody] SaveViolationDto dto) => Result(await _setup.SaveViolation(dto, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.DeleteViolation)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> DeleteViolation([FromBody] int id) => Result(await _setup.DeleteViolation(id));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.LoadDefaults)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> LoadDefaults() => Result(await _setup.LoadDefaults(Me));

        [HttpGet(APIRoutes.EmployeeRelationsRoute.Templates)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Templates() => Result(await _setup.Templates());

        [HttpPost(APIRoutes.EmployeeRelationsRoute.SaveTemplate)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SaveTemplate([FromBody] LetterTemplateDto dto) => Result(await _setup.SaveTemplate(dto, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.DeleteTemplate)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> DeleteTemplate([FromBody] int id) => Result(await _setup.DeleteTemplate(id));

        // ---------------------------------------------------------- cases
        [HttpGet(APIRoutes.EmployeeRelationsRoute.Cases)]
        public async Task<IActionResult> Cases([FromQuery] ErCaseStatus? status, [FromQuery] string? search, [FromQuery] int? userId) =>
            Result(await _cases.Cases(Caller, status, search, userId));

        [HttpGet(APIRoutes.EmployeeRelationsRoute.Case)]
        public async Task<IActionResult> Case([FromQuery] int id) => Result(await _cases.Case(id, Caller));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.Report)]
        public async Task<IActionResult> Report([FromBody] ReportCaseDto dto) => Result(await _cases.Report(dto, Caller));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.StartInvestigation)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> StartInvestigation([FromBody] StartInvestigationDto dto) => Result(await _cases.StartInvestigation(dto, Caller));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.SaveSession)]
        public async Task<IActionResult> SaveSession([FromBody] SaveSessionDto dto) => Result(await _cases.SaveSession(dto, Caller));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.DeleteSession)]
        public async Task<IActionResult> DeleteSession([FromBody] int id) => Result(await _cases.DeleteSession(id, Caller));

        /// <summary>The employee's written answer to a summons.</summary>
        [HttpPost(APIRoutes.EmployeeRelationsRoute.Statement)]
        public async Task<IActionResult> Statement([FromBody] StatementDto dto) => Result(await _cases.Statement(dto, Me));

        [HttpGet(APIRoutes.EmployeeRelationsRoute.Suggest)]
        public async Task<IActionResult> Suggest([FromQuery] int caseId, [FromQuery] int? violationId, [FromQuery] string? date) =>
            Result(await _cases.Suggest(caseId, violationId, date, Caller));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.Decide)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Decide([FromBody] DecideCaseDto dto) => Result(await _cases.Decide(dto, Caller));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.Dismiss)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Dismiss([FromBody] DismissCaseDto dto) => Result(await _cases.Dismiss(dto, Caller));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.UploadCaseFile)]
        public async Task<IActionResult> UploadCaseFile([FromForm] int id, IFormFile file)
        {
            if (file == null) return Result(ResponseDTO.Error("Select a file"));
            await using var s = file.OpenReadStream();
            return Result(await _cases.UploadFile(id, s, file.FileName, file.Length, Caller));
        }

        [HttpGet(APIRoutes.EmployeeRelationsRoute.DownloadFile)]
        public async Task<IActionResult> DownloadFile([FromQuery] int fileId)
        {
            var f = await _cases.Download(fileId, Caller);
            if (f == null) return NotFound();
            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(f.Value.Content, f.Value.File.ContentType, f.Value.File.FileName);
        }

        // ---------------------------------------------------------- penalties, appeals, payroll
        [HttpGet(APIRoutes.EmployeeRelationsRoute.Penalties)]
        public async Task<IActionResult> Penalties([FromQuery] int? userId, [FromQuery] bool activeOnly, [FromQuery] string? search) =>
            Result(await _penalties.Penalties(Caller, userId, activeOnly, search));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.CancelPenalty)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> CancelPenalty([FromBody] CancelPenaltyDto dto) => Result(await _penalties.Cancel(dto, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.Appeal)]
        public async Task<IActionResult> Appeal([FromBody] SubmitAppealDto dto) => Result(await _penalties.SubmitAppeal(dto, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.WithdrawAppeal)]
        public async Task<IActionResult> WithdrawAppeal([FromBody] int id) => Result(await _penalties.WithdrawAppeal(id, Me));

        [HttpGet(APIRoutes.EmployeeRelationsRoute.Appeals)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Appeals([FromQuery] AppealStatus? status) => Result(await _penalties.Appeals(status));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.DecideAppeal)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> DecideAppeal([FromBody] DecideAppealDto dto) => Result(await _penalties.DecideAppeal(dto, Me));

        [HttpGet(APIRoutes.EmployeeRelationsRoute.Payroll)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Payroll([FromQuery] string? period, [FromQuery] PayrollStatus? status) => Result(await _penalties.Payroll(period, status));

        [HttpGet(APIRoutes.EmployeeRelationsRoute.PayrollExcel)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> PayrollExcel([FromQuery] string? period) =>
            File(await _penalties.PayrollExcel(period), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"deductions-{period ?? "all"}.xlsx");

        [HttpPost(APIRoutes.EmployeeRelationsRoute.MarkPayrollSent)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> MarkPayrollSent([FromBody] MarkPayrollDto dto) => Result(await _penalties.MarkSent(dto, Me));

        // ---------------------------------------------------------- complaints
        [HttpPost(APIRoutes.EmployeeRelationsRoute.Complaint)]
        public async Task<IActionResult> Complaint([FromBody] SubmitComplaintDto dto) => Result(await _complaints.Submit(dto, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.WithdrawComplaint)]
        public async Task<IActionResult> WithdrawComplaint([FromBody] int id) => Result(await _complaints.Withdraw(id, Me));

        [HttpGet(APIRoutes.EmployeeRelationsRoute.Complaints)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Complaints([FromQuery] ComplaintStatus? status, [FromQuery] string? search) => Result(await _complaints.List(status, search));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.HandleComplaint)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> HandleComplaint([FromBody] HandleComplaintDto dto) => Result(await _complaints.Handle(dto, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.EscalateComplaint)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> EscalateComplaint([FromBody] EscalateComplaintDto dto) => Result(await _complaints.Escalate(dto, Me));

        // ---------------------------------------------------------- policies
        [HttpGet(APIRoutes.EmployeeRelationsRoute.Policies)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Policies() => Result(await _policies.Policies());

        [HttpPost(APIRoutes.EmployeeRelationsRoute.SavePolicy)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SavePolicy([FromBody] SavePolicyDto dto) => Result(await _policies.SavePolicy(dto, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.PublishPolicy)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> PublishPolicy([FromBody] int id) => Result(await _policies.Publish(id, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.ArchivePolicy)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> ArchivePolicy([FromBody] int id) => Result(await _policies.Archive(id, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.DeletePolicy)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> DeletePolicy([FromBody] int id) => Result(await _policies.DeletePolicy(id));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.UploadPolicyFile)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> UploadPolicyFile([FromForm] int id, IFormFile file)
        {
            if (file == null) return Result(ResponseDTO.Error("Select a file"));
            await using var s = file.OpenReadStream();
            return Result(await _policies.UploadFile(id, s, file.FileName, file.Length, Me));
        }

        [HttpGet(APIRoutes.EmployeeRelationsRoute.PolicyAcks)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> PolicyAcks([FromQuery] int policyId, [FromQuery] bool pendingOnly) => Result(await _policies.Acks(policyId, pendingOnly));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.RemindPolicy)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> RemindPolicy([FromBody] int id) => Result(await _policies.RemindNow(id));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.AcknowledgePolicy)]
        public async Task<IActionResult> AcknowledgePolicy([FromBody] int id) => Result(await _policies.Acknowledge(id, Me));

        // ---------------------------------------------------------- letters and signature
        [HttpGet(APIRoutes.EmployeeRelationsRoute.Letters)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Letters([FromQuery] int? userId, [FromQuery] ErLetterType? type, [FromQuery] bool unsignedOnly, [FromQuery] string? search) =>
            Result(await _letters.Letters(userId, type, unsignedOnly, search));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.RenderLetter)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> RenderLetter([FromBody] RenderLetterDto dto) => Result(await _letters.Render(dto));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.IssueLetter)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> IssueLetter([FromBody] IssueLetterDto dto) => Result(await _letters.Issue(dto, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.Refusal)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Refusal([FromBody] RefusalDto dto) => Result(await _letters.Refusal(dto, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.ReadLetter)]
        public async Task<IActionResult> ReadLetter([FromBody] int id) => Result(await _letters.MarkRead(id, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.SignCode)]
        public async Task<IActionResult> SignCode([FromBody] SignRequestDto dto) => Result(await _letters.RequestCode(dto, Me));

        [HttpPost(APIRoutes.EmployeeRelationsRoute.Sign)]
        public async Task<IActionResult> Sign([FromBody] SignConfirmDto dto) =>
            Result(await _letters.Confirm(dto, Me, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString()));

        /// <summary>The employee's page: penalties, letters, summons, complaints, policies.</summary>
        [HttpGet(APIRoutes.EmployeeRelationsRoute.Mine)]
        public async Task<IActionResult> Mine() => Result(await _letters.Mine(Me));
    }
}
