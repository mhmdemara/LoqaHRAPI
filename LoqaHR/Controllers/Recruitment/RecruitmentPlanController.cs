using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Recruitment;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;


[Authorize(Roles = "admin,superadmin,hr")]
[ApiController]
public class RecruitmentPlanController : BaseController
{
    private readonly IManpowerPlanRepo _plans;

    public RecruitmentPlanController(IManpowerPlanRepo plans) => _plans = plans;

    private int Me => HttpContext.GetUserId();

    [HttpGet(APIRoutes.RecruitmentRoutes.GetPlans)]
    public async Task<IActionResult> GetPlans([FromQuery] int? fiscalYear) => Result(await _plans.GetPlans(fiscalYear));

    [HttpGet(APIRoutes.RecruitmentRoutes.GetPlan)]
    public async Task<IActionResult> GetPlan(int id) => Result(await _plans.GetPlan(id));

    [HttpPost(APIRoutes.RecruitmentRoutes.SavePlan)]
    public async Task<IActionResult> SavePlan([FromBody] SaveManpowerPlanDto model) => Result(await _plans.SavePlan(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.ActivatePlan)]
    public async Task<IActionResult> ActivatePlan(int id) => Result(await _plans.Activate(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.ClosePlan)]
    public async Task<IActionResult> ClosePlan(int id, [FromBody] RecReasonDto model) => Result(await _plans.Close(Me, id, model?.Reason));

    [HttpPost(APIRoutes.RecruitmentRoutes.DeletePlan)]
    public async Task<IActionResult> DeletePlan(int id) => Result(await _plans.Delete(Me, id));

    private IActionResult Result(ResponseDTO response)
        => response.IsSuccess ? Ok(response) : BadRequest(response);
}
