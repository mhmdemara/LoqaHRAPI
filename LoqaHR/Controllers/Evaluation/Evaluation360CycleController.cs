using System;
using System.Threading.Tasks;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Evaluation360;
using LoqaHR.Services.Evaluation360;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;

/// <summary>HR cycle management: participants, raters, launch / close / publish, dashboard, export.</summary>
[Authorize(Roles = "admin,hr")]
[ApiController]
public class Evaluation360CycleController : BaseController
{
    private readonly IEvaluation360Cycle _cycle;
    private readonly IEvaluation360Report _report;

    public Evaluation360CycleController(IEvaluation360Cycle cycle, IEvaluation360Report report)
    {
        _cycle = cycle;
        _report = report;
    }

    [HttpGet(Evaluation360Routes.GetCycles)]
    public async Task<IActionResult> GetCycles() => Result(await _cycle.GetCycles());

    [HttpGet(Evaluation360Routes.GetCycleById)]
    public async Task<IActionResult> GetCycleById(int id) => Result(await _cycle.GetCycleById(id));

    [HttpPost(Evaluation360Routes.SaveCycle)]
    public async Task<IActionResult> SaveCycle([FromBody] SaveEvalCycleDto model)
        => Result(await _cycle.SaveCycle(HttpContext.GetUserId(), model));

    [HttpPost(Evaluation360Routes.DeleteCycle)]
    public async Task<IActionResult> DeleteCycle(int id) => Result(await _cycle.DeleteCycle(id));

    [HttpPost(Evaluation360Routes.GenerateParticipants)]
    public async Task<IActionResult> GenerateParticipants([FromBody] GenerateParticipantsDto model)
        => Result(await _cycle.GenerateParticipants(HttpContext.GetUserId(), model));

    [HttpGet(Evaluation360Routes.GetParticipants)]
    public async Task<IActionResult> GetParticipants([FromQuery] EvalParticipantFilterDto filter)
        => Result(await _cycle.GetParticipants(filter));

    [HttpPost(Evaluation360Routes.RemoveParticipant)]
    public async Task<IActionResult> RemoveParticipant(int id) => Result(await _cycle.RemoveParticipant(id));

    [HttpGet(Evaluation360Routes.GetAssignments)]
    public async Task<IActionResult> GetAssignments(int participantId) => Result(await _cycle.GetAssignments(participantId));

    [HttpPost(Evaluation360Routes.AddAssignment)]
    public async Task<IActionResult> AddAssignment([FromBody] AddEvalAssignmentDto model)
        => Result(await _cycle.AddAssignment(HttpContext.GetUserId(), model));

    [HttpPost(Evaluation360Routes.RemoveAssignment)]
    public async Task<IActionResult> RemoveAssignment(int id) => Result(await _cycle.RemoveAssignment(id));

    [HttpPost(Evaluation360Routes.Launch)]
    public async Task<IActionResult> Launch(int id) => Result(await _cycle.Launch(HttpContext.GetUserId(), id));

    [HttpPost(Evaluation360Routes.Close)]
    public async Task<IActionResult> Close(int id) => Result(await _cycle.Close(HttpContext.GetUserId(), id));

    [HttpPost(Evaluation360Routes.Reopen)]
    public async Task<IActionResult> Reopen(int id) => Result(await _cycle.Reopen(HttpContext.GetUserId(), id));

    [HttpPost(Evaluation360Routes.Publish)]
    public async Task<IActionResult> Publish(int id) => Result(await _cycle.Publish(HttpContext.GetUserId(), id));

    [HttpPost(Evaluation360Routes.Cancel)]
    public async Task<IActionResult> Cancel(int id) => Result(await _cycle.Cancel(HttpContext.GetUserId(), id));

    [HttpPost(Evaluation360Routes.SendReminders)]
    public async Task<IActionResult> SendReminders(int id) => Result(await _cycle.SendReminders(id));

    [HttpGet(Evaluation360Routes.Dashboard)]
    public async Task<IActionResult> Dashboard(int id) => Result(await _cycle.GetDashboard(id));

    [HttpGet(Evaluation360Routes.ExportResults)]
    public async Task<IActionResult> ExportResults(int id)
    {
        var file = await _report.ExportCycleResults(id);
        if (file == null) return BadRequest(ResponseDTO.Error("Cycle not found"));
        return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"Evaluation360_Results_{id}_{DateTime.Now:yyyyMMdd}.xlsx");
    }

    private IActionResult Result(ResponseDTO response)
        => response.IsSuccess ? Ok(response) : BadRequest(response);
}
