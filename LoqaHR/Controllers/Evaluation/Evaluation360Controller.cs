using System.Threading.Tasks;
using LoqaHR.Access;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Evaluation360;
using LoqaHR.Services.Evaluation360;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;

/// <summary>Any logged-in employee: evaluations to fill, own results, team results (managers), report.</summary>
[Authorize]
[ApiController]
public class Evaluation360Controller : BaseController
{
    private readonly IEvaluation360Rater _rater;
    private readonly IEvaluation360Report _report;

    public Evaluation360Controller(IEvaluation360Rater rater, IEvaluation360Report report)
    {
        _rater = rater;
        _report = report;
    }

    [HttpGet(Evaluation360Routes.MyEvaluations)]
    public async Task<IActionResult> GetMyEvaluations()
        => Result(await _rater.GetMyEvaluations(HttpContext.GetUserId()));

    [HttpGet(Evaluation360Routes.GetForm)]
    public async Task<IActionResult> GetForm(int assignmentId)
        => Result(await _rater.GetForm(HttpContext.GetUserId(), assignmentId));

    [HttpPost(Evaluation360Routes.SaveEvaluation)]
    public async Task<IActionResult> SaveEvaluation([FromBody] SaveEvaluationDto model)
        => Result(await _rater.SaveEvaluation(HttpContext.GetUserId(), model));

    [HttpGet(Evaluation360Routes.MyResults)]
    public async Task<IActionResult> GetMyResults()
        => Result(await _report.GetMyResults(HttpContext.GetUserId()));

    [HttpGet(Evaluation360Routes.TeamResults)]
    public async Task<IActionResult> GetTeamResults([FromQuery] int? cycleId)
        => Result(await _report.GetTeamResults(HttpContext.GetUserId(), cycleId));

    [HttpGet(Evaluation360Routes.ParticipantReport)]
    public async Task<IActionResult> GetReport(int participantId)
    {
        bool isHrOrAdmin = User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);
        return Result(await _report.GetParticipantReport(HttpContext.GetUserId(), isHrOrAdmin, participantId));
    }

    private IActionResult Result(ResponseDTO response)
        => response.IsSuccess ? Ok(response) : BadRequest(response);
}
