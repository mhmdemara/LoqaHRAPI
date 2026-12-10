using LoqaHR.Access;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Performance;
using LoqaHR.Dtos.Performance;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Performance;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Performance (phase 2): competency framework, goal cycles and plans, check-ins, PIP and IDP.
    /// Every signed-in user: his own goals, check-ins, PIPs and IDPs; a manager: his direct reports;
    /// HR / admin: everyone and the setup (cycles, company goals, competency levels, job profiles).
    /// </summary>
    [Authorize]
    [ApiController]
    public class PerformanceController : BaseController
    {
        private const string Hr = "admin,hr,superadmin";
        private readonly ICompetencyFramework _competencies;
        private readonly IGoalService _goals;
        private readonly ICheckInService _checkIns;
        private readonly IPipService _pips;
        private readonly IIdpService _idps;
        private readonly IPerformanceDashboard _dashboard;
        private readonly PerformanceCore _core;

        public PerformanceController(ICompetencyFramework competencies, IGoalService goals, ICheckInService checkIns, IPipService pips,
            IIdpService idps, IPerformanceDashboard dashboard, PerformanceCore core)
        {
            _core = core;
            _competencies = competencies;
            _goals = goals;
            _checkIns = checkIns;
            _pips = pips;
            _idps = idps;
            _dashboard = dashboard;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);
        private PerfCaller Caller => new(HttpContext.GetUserId(), IsHr);
        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        /// <summary>Employees I manage (my direct reports; HR: search everyone).</summary>
        [HttpGet(APIRoutes.PerformanceRoute.People)]
        public async Task<IActionResult> People([FromQuery] string? search) =>
            Ok(ResponseDTO.Succeeded(PerformanceCore.Ok, await _core.ScopeAsync(Caller, search)));

        // ---------------------------------------------------------- competency framework
        [HttpGet(APIRoutes.PerformanceRoute.Competencies)]
        public async Task<IActionResult> Competencies() => Result(await _competencies.Competencies());

        [HttpPost(APIRoutes.PerformanceRoute.SaveCompetencyLevels)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SaveCompetencyLevels([FromBody] SaveCompetencyLevelsDto dto) =>
            Result(await _competencies.SaveLevels(dto, HttpContext.GetUserId()));

        [HttpGet(APIRoutes.PerformanceRoute.JobProfiles)]
        public async Task<IActionResult> JobProfiles() => Result(await _competencies.JobProfiles());

        [HttpPost(APIRoutes.PerformanceRoute.SaveJobProfile)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SaveJobProfile([FromBody] SaveJobCompetenciesDto dto) =>
            Result(await _competencies.SaveJobProfile(dto, HttpContext.GetUserId()));

        /// <summary>Required and current competency levels of an employee (default: me).</summary>
        [HttpGet(APIRoutes.PerformanceRoute.EmployeeCompetencies)]
        public async Task<IActionResult> EmployeeCompetencies([FromQuery] int? userId) =>
            Result(await _competencies.EmployeeCompetencies(userId ?? HttpContext.GetUserId(), Caller));

        [HttpPost(APIRoutes.PerformanceRoute.AssessCompetency)]
        public async Task<IActionResult> AssessCompetency([FromBody] AssessCompetencyDto dto) => Result(await _competencies.Assess(dto, Caller));

        // ---------------------------------------------------------- goal cycles and company / department goals
        [HttpGet(APIRoutes.PerformanceRoute.GoalCycles)]
        public async Task<IActionResult> GoalCycles() => Result(await _goals.Cycles(IsHr));

        [HttpPost(APIRoutes.PerformanceRoute.SaveGoalCycle)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SaveGoalCycle([FromBody] SaveGoalCycleDto dto) => Result(await _goals.SaveCycle(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.PerformanceRoute.GoalCycleStatus)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> GoalCycleStatus([FromBody] GoalCycleStatusDto dto) => Result(await _goals.SetCycleStatus(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.PerformanceRoute.DeleteGoalCycle)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> DeleteGoalCycle([FromBody] int id) => Result(await _goals.DeleteCycle(id));

        [HttpGet(APIRoutes.PerformanceRoute.OrgGoals)]
        public async Task<IActionResult> OrgGoals([FromQuery] int cycleId, [FromQuery] string? departmentCode) =>
            Result(await _goals.OrgGoals(cycleId, departmentCode));

        [HttpPost(APIRoutes.PerformanceRoute.SaveGoal)]
        public async Task<IActionResult> SaveGoal([FromBody] SaveGoalDto dto) => Result(await _goals.SaveGoal(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.DeleteGoal)]
        public async Task<IActionResult> DeleteGoal([FromBody] int id) => Result(await _goals.DeleteGoal(id, Caller));

        // ---------------------------------------------------------- plans
        [HttpGet(APIRoutes.PerformanceRoute.MyPlan)]
        public async Task<IActionResult> MyPlan([FromQuery] int? cycleId) => Result(await _goals.MyPlan(cycleId, Caller));

        [HttpGet(APIRoutes.PerformanceRoute.Plan)]
        public async Task<IActionResult> Plan([FromQuery] int id) => Result(await _goals.Plan(id, Caller));

        [HttpGet(APIRoutes.PerformanceRoute.PlanOf)]
        public async Task<IActionResult> PlanOf([FromQuery] int userId, [FromQuery] int cycleId) => Result(await _goals.PlanOf(userId, cycleId, Caller));

        [HttpGet(APIRoutes.PerformanceRoute.TeamPlans)]
        public async Task<IActionResult> TeamPlans([FromQuery] int cycleId, [FromQuery] string? search, [FromQuery] GoalPlanStatus? status, [FromQuery] string? departmentCode) =>
            Result(await _goals.TeamPlans(cycleId, Caller, search, status, departmentCode));

        [HttpPost(APIRoutes.PerformanceRoute.SubmitPlan)]
        public async Task<IActionResult> SubmitPlan([FromBody] int planId) => Result(await _goals.Submit(planId, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.DecidePlan)]
        public async Task<IActionResult> DecidePlan([FromBody] GoalPlanDecisionDto dto) => Result(await _goals.Decide(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.GoalProgress)]
        public async Task<IActionResult> GoalProgress([FromBody] GoalProgressDto dto) => Result(await _goals.UpdateProgress(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.MidReview)]
        public async Task<IActionResult> MidReview([FromBody] MidReviewDto dto) => Result(await _goals.MidReview(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.SelfRate)]
        public async Task<IActionResult> SelfRate([FromBody] RatePlanDto dto) => Result(await _goals.SelfRate(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.RatePlan)]
        public async Task<IActionResult> RatePlan([FromBody] RatePlanDto dto) => Result(await _goals.Rate(dto, Caller));

        [HttpGet(APIRoutes.PerformanceRoute.Summary)]
        public async Task<IActionResult> Summary([FromQuery] int? cycleId, [FromQuery] string? departmentCode) =>
            Result(await _dashboard.Summary(cycleId, Caller, departmentCode));

        // ---------------------------------------------------------- check-ins
        [HttpGet(APIRoutes.PerformanceRoute.CheckIns)]
        public async Task<IActionResult> CheckIns([FromQuery] int? userId) => Result(await _checkIns.List(userId, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.SaveCheckIn)]
        public async Task<IActionResult> SaveCheckIn([FromBody] SaveCheckInDto dto) => Result(await _checkIns.Save(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.DeleteCheckIn)]
        public async Task<IActionResult> DeleteCheckIn([FromBody] int id) => Result(await _checkIns.Delete(id, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.AcknowledgeCheckIn)]
        public async Task<IActionResult> AcknowledgeCheckIn([FromBody] AcknowledgeDto dto) => Result(await _checkIns.Acknowledge(dto, Caller));

        // ---------------------------------------------------------- PIP
        [HttpGet(APIRoutes.PerformanceRoute.Pips)]
        public async Task<IActionResult> Pips([FromQuery] PipStatus? status, [FromQuery] string? search) => Result(await _pips.List(Caller, status, search));

        [HttpGet(APIRoutes.PerformanceRoute.MyPips)]
        public async Task<IActionResult> MyPips() => Result(await _pips.Mine(Caller));

        [HttpGet(APIRoutes.PerformanceRoute.Pip)]
        public async Task<IActionResult> Pip([FromQuery] int id) => Result(await _pips.Get(id, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.SavePip)]
        public async Task<IActionResult> SavePip([FromBody] SavePipDto dto) => Result(await _pips.Save(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.StartPip)]
        public async Task<IActionResult> StartPip([FromBody] int id) => Result(await _pips.Start(id, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.AcknowledgePip)]
        public async Task<IActionResult> AcknowledgePip([FromBody] AcknowledgeDto dto) => Result(await _pips.Acknowledge(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.PipReview)]
        public async Task<IActionResult> PipReview([FromBody] PipReviewInputDto dto) => Result(await _pips.AddReview(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.ClosePip)]
        public async Task<IActionResult> ClosePip([FromBody] ClosePipDto dto) => Result(await _pips.Close(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.DeletePip)]
        public async Task<IActionResult> DeletePip([FromBody] int id) => Result(await _pips.Delete(id, Caller));

        [HttpGet(APIRoutes.PerformanceRoute.PipCandidates)]
        public async Task<IActionResult> PipCandidates() => Result(await _pips.Candidates(Caller));

        // ---------------------------------------------------------- IDP
        [HttpGet(APIRoutes.PerformanceRoute.MyIdps)]
        public async Task<IActionResult> MyIdps() => Result(await _idps.Mine(Caller));

        [HttpGet(APIRoutes.PerformanceRoute.TeamIdps)]
        public async Task<IActionResult> TeamIdps([FromQuery] IdpStatus? status, [FromQuery] string? search) => Result(await _idps.Team(Caller, status, search));

        [HttpGet(APIRoutes.PerformanceRoute.Idp)]
        public async Task<IActionResult> Idp([FromQuery] int id) => Result(await _idps.Get(id, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.SaveIdp)]
        public async Task<IActionResult> SaveIdp([FromBody] SaveIdpDto dto) => Result(await _idps.Save(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.SubmitIdp)]
        public async Task<IActionResult> SubmitIdp([FromBody] int id) => Result(await _idps.Submit(id, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.DecideIdp)]
        public async Task<IActionResult> DecideIdp([FromBody] IdpDecisionDto dto) => Result(await _idps.Decide(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.IdpItemProgress)]
        public async Task<IActionResult> IdpItemProgress([FromBody] IdpItemProgressDto dto) => Result(await _idps.UpdateItem(dto, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.CancelIdp)]
        public async Task<IActionResult> CancelIdp([FromBody] int id) => Result(await _idps.Cancel(id, Caller));

        [HttpPost(APIRoutes.PerformanceRoute.DeleteIdp)]
        public async Task<IActionResult> DeleteIdp([FromBody] int id) => Result(await _idps.Delete(id, Caller));
    }
}
