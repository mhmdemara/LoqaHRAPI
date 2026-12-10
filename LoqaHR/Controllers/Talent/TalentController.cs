using LoqaHR.Access;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Talent;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Performance;
using LoqaHR.Services.Talent;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Talent management (phase 2): talent reviews / 9-box with calibration, key talent, succession for
    /// critical positions, career paths and internal opportunities. Managers: their team; HR: everything.
    /// </summary>
    [Authorize]
    [ApiController]
    public class TalentController : BaseController
    {
        private const string Hr = "admin,hr,superadmin";
        private readonly ITalentReviewService _reviews;
        private readonly ISuccessionService _succession;
        private readonly ICareerService _career;

        public TalentController(ITalentReviewService reviews, ISuccessionService succession, ICareerService career)
        {
            _reviews = reviews;
            _succession = succession;
            _career = career;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);
        private PerfCaller Caller => new(HttpContext.GetUserId(), IsHr);
        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        // ---------------------------------------------------------- talent reviews
        [HttpGet(APIRoutes.TalentRoute.Reviews)]
        public async Task<IActionResult> Reviews() => Result(await _reviews.Reviews(Caller));

        [HttpPost(APIRoutes.TalentRoute.SaveReview)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SaveReview([FromBody] SaveTalentReviewDto dto) => Result(await _reviews.SaveReview(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.TalentRoute.ReviewStatus)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> ReviewStatus([FromBody] TalentReviewStatusDto dto) => Result(await _reviews.SetStatus(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.TalentRoute.DeleteReview)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> DeleteReview([FromBody] int id) => Result(await _reviews.DeleteReview(id));

        [HttpGet(APIRoutes.TalentRoute.Grid)]
        public async Task<IActionResult> Grid([FromQuery] int reviewId) => Result(await _reviews.Grid(reviewId, Caller));

        [HttpPost(APIRoutes.TalentRoute.ManagerInput)]
        public async Task<IActionResult> ManagerInput([FromBody] ManagerInputDto dto) => Result(await _reviews.ManagerInput(dto, Caller));

        [HttpPost(APIRoutes.TalentRoute.Calibrate)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> Calibrate([FromBody] CalibrateDto dto) => Result(await _reviews.Calibrate(dto, Caller));

        [HttpGet(APIRoutes.TalentRoute.KeyTalent)]
        public async Task<IActionResult> KeyTalent() => Result(await _reviews.KeyTalent(Caller));

        // ---------------------------------------------------------- succession
        [HttpGet(APIRoutes.TalentRoute.Succession)]
        public async Task<IActionResult> Succession() => Result(await _succession.Summary(Caller));

        [HttpPost(APIRoutes.TalentRoute.SavePosition)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SavePosition([FromBody] SaveCriticalPositionDto dto) => Result(await _succession.SavePosition(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.TalentRoute.DeletePosition)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> DeletePosition([FromBody] int id) => Result(await _succession.DeletePosition(id));

        [HttpPost(APIRoutes.TalentRoute.Nominate)]
        public async Task<IActionResult> Nominate([FromBody] NominateDto dto) => Result(await _succession.Nominate(dto, Caller));

        [HttpPost(APIRoutes.TalentRoute.ApproveSuccessor)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> ApproveSuccessor([FromBody] int id) => Result(await _succession.Approve(id, Caller));

        [HttpPost(APIRoutes.TalentRoute.RemoveSuccessor)]
        public async Task<IActionResult> RemoveSuccessor([FromBody] int id) => Result(await _succession.RemoveSuccessor(id, Caller));

        [HttpGet(APIRoutes.TalentRoute.Suggestions)]
        public async Task<IActionResult> Suggestions([FromQuery] int positionId) => Result(await _succession.Suggestions(positionId, Caller));

        // ---------------------------------------------------------- career paths
        [HttpGet(APIRoutes.TalentRoute.Paths)]
        public async Task<IActionResult> Paths() => Result(await _career.Paths());

        [HttpPost(APIRoutes.TalentRoute.SavePath)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> SavePath([FromBody] SaveCareerPathDto dto) => Result(await _career.SavePath(dto, HttpContext.GetUserId()));

        [HttpPost(APIRoutes.TalentRoute.DeletePath)]
        [Authorize(Roles = Hr)]
        public async Task<IActionResult> DeletePath([FromBody] int id) => Result(await _career.DeletePath(id));

        /// <summary>employeeId 0 = me.</summary>
        [HttpGet(APIRoutes.TalentRoute.Career)]
        public async Task<IActionResult> Career([FromQuery] int employeeId) =>
            Result(await _career.Career(employeeId > 0 ? employeeId : HttpContext.GetUserId(), Caller));

        // ---------------------------------------------------------- internal opportunities
        [HttpGet(APIRoutes.TalentRoute.Opportunities)]
        public async Task<IActionResult> Opportunities() => Result(await _career.Opportunities(HttpContext.GetUserId()));

        [HttpPost(APIRoutes.TalentRoute.Apply)]
        public async Task<IActionResult> Apply([FromBody] InternalApplyDto dto) => Result(await _career.Apply(dto, HttpContext.GetUserId()));

        [HttpGet(APIRoutes.TalentRoute.MyApplications)]
        public async Task<IActionResult> MyApplications() => Result(await _career.MyApplications(HttpContext.GetUserId()));

        [HttpPost(APIRoutes.TalentRoute.Withdraw)]
        public async Task<IActionResult> Withdraw([FromBody] int id) => Result(await _career.Withdraw(id, HttpContext.GetUserId()));
    }
}
