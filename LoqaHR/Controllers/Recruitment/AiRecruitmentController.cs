using System.Threading.Tasks;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Ai;
using LoqaHR.Services.Ai;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;

/// <summary>
/// AI recruitment assistant (phase 3): CV screening and ranking, job descriptions, interview questions and a
/// summary for the hiring manager, with the company's own AI provider (settings group "ai").
/// Access follows the recruitment rules (team / recruiter of the opening / hiring manager / interview panel),
/// checked in the service. The assistant only advises; stages are moved by people.
/// </summary>
[Authorize]
[ApiController]
public class AiRecruitmentController : BaseController
{
    private readonly IAiRecruitmentService _ai;

    public AiRecruitmentController(IAiRecruitmentService ai) => _ai = ai;

    private int Me => HttpContext.GetUserId();

    private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

    [HttpGet(APIRoutes.AiRoute.Status)]
    public async Task<IActionResult> Status() => Result(await _ai.Status(Me));

    [HttpPost(APIRoutes.AiRoute.Test)]
    public async Task<IActionResult> Test() => Result(await _ai.Test(Me));

    [HttpGet(APIRoutes.AiRoute.Usage)]
    public async Task<IActionResult> Usage() => Result(await _ai.Usage(Me));

    [HttpPost(APIRoutes.AiRoute.Screen)]
    public async Task<IActionResult> Screen([FromBody] AiScreenDto dto) => Result(await _ai.Screen(dto, Me));

    [HttpPost(APIRoutes.AiRoute.ScreenOpening)]
    public async Task<IActionResult> ScreenOpening([FromBody] AiScreenOpeningDto dto) => Result(await _ai.ScreenOpening(dto, Me));

    [HttpGet(APIRoutes.AiRoute.OpeningScreenings)]
    public async Task<IActionResult> OpeningScreenings([FromQuery] int openingId) => Result(await _ai.OpeningScreenings(openingId, Me));

    [HttpGet(APIRoutes.AiRoute.ApplicationScreening)]
    public async Task<IActionResult> ApplicationScreening([FromQuery] int applicationId) => Result(await _ai.ApplicationScreening(applicationId, Me));

    [HttpPost(APIRoutes.AiRoute.JobDescription)]
    public async Task<IActionResult> JobDescription([FromBody] AiJobDescriptionRequestDto dto) => Result(await _ai.JobDescription(dto, Me));

    [HttpPost(APIRoutes.AiRoute.ApplyJobDescription)]
    public async Task<IActionResult> ApplyJobDescription([FromBody] AiApplyJobDescriptionDto dto) => Result(await _ai.ApplyJobDescription(dto, Me));

    [HttpPost(APIRoutes.AiRoute.InterviewQuestions)]
    public async Task<IActionResult> InterviewQuestions([FromBody] AiQuestionsRequestDto dto) => Result(await _ai.InterviewQuestions(dto, Me));

    [HttpPost(APIRoutes.AiRoute.ManagerSummary)]
    public async Task<IActionResult> ManagerSummary([FromBody] AiSummaryRequestDto dto) => Result(await _ai.ManagerSummary(dto, Me));

    [HttpGet(APIRoutes.AiRoute.Outputs)]
    public async Task<IActionResult> Outputs([FromQuery] int? applicationId, [FromQuery] int? openingId, [FromQuery] string? feature) =>
        Result(await _ai.Outputs(applicationId, openingId, feature, Me));
}
