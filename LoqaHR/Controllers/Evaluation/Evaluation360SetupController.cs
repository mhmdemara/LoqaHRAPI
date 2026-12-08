using System.Threading.Tasks;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Evaluation360;
using LoqaHR.Services.Evaluation360;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;

/// <summary>HR setup: competencies, questions and job templates.</summary>
[Authorize(Roles = "admin,hr")]
[ApiController]
public class Evaluation360SetupController : BaseController
{
    private readonly IEvaluation360Setup _setup;

    public Evaluation360SetupController(IEvaluation360Setup setup)
    {
        _setup = setup;
    }

    [HttpGet(Evaluation360Routes.GetCompetencies)]
    public async Task<IActionResult> GetCompetencies([FromQuery] bool activeOnly = false)
        => Result(await _setup.GetCompetencies(activeOnly));

    [HttpPost(Evaluation360Routes.SaveCompetency)]
    public async Task<IActionResult> SaveCompetency([FromBody] SaveEvalCompetencyDto model)
        => Result(await _setup.SaveCompetency(HttpContext.GetUserId(), model));

    [HttpPost(Evaluation360Routes.DeleteCompetency)]
    public async Task<IActionResult> DeleteCompetency(int id)
        => Result(await _setup.DeleteCompetency(id));

    [HttpPost(Evaluation360Routes.SaveQuestion)]
    public async Task<IActionResult> SaveQuestion([FromBody] SaveEvalQuestionDto model)
        => Result(await _setup.SaveQuestion(HttpContext.GetUserId(), model));

    [HttpPost(Evaluation360Routes.DeleteQuestion)]
    public async Task<IActionResult> DeleteQuestion(int id)
        => Result(await _setup.DeleteQuestion(id));

    [HttpGet(Evaluation360Routes.GetTemplates)]
    public async Task<IActionResult> GetTemplates()
        => Result(await _setup.GetTemplates());

    [HttpGet(Evaluation360Routes.GetTemplateById)]
    public async Task<IActionResult> GetTemplateById(int id)
        => Result(await _setup.GetTemplateById(id));

    [HttpPost(Evaluation360Routes.SaveTemplate)]
    public async Task<IActionResult> SaveTemplate([FromBody] SaveEvalTemplateDto model)
        => Result(await _setup.SaveTemplate(HttpContext.GetUserId(), model));

    [HttpPost(Evaluation360Routes.DeleteTemplate)]
    public async Task<IActionResult> DeleteTemplate(int id)
        => Result(await _setup.DeleteTemplate(id));

    [HttpGet(Evaluation360Routes.GetJobNames)]
    public async Task<IActionResult> GetJobNames()
        => Result(await _setup.GetJobNames());

    [HttpGet(Evaluation360Routes.GetEmployeesLookup)]
    public async Task<IActionResult> GetEmployeesLookup([FromQuery] string? search)
        => Result(await _setup.GetEmployeesLookup(search));

    private IActionResult Result(ResponseDTO response)
        => response.IsSuccess ? Ok(response) : BadRequest(response);
}
