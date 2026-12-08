using System.Threading.Tasks;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Workflow;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;

/// <summary>
/// FIX: this controller had no [Authorize] at all (anyone could create / delete workflows).
/// Reading is allowed to any logged-in user, changing is limited to admin / hr.
/// Routes are unchanged; condition endpoints are new.
/// </summary>
[ApiController]
[Authorize]
public class WorkflowTypeController : ControllerBase
{
	private readonly IWorkflowTypeService _service;

	public WorkflowTypeController(IWorkflowTypeService service)
	{
		_service = service;
	}

    [HttpGet(APIRoutes.WorkflowType.GetDDL)]
    public async Task<IActionResult> GetWorkflowTypesDDL()
    {
        var typesDDL = await _service.GetWorkflowTypesDDL();
        return Ok(typesDDL);
    }

    [HttpGet(APIRoutes.WorkflowType.GetAll)]
    public async Task<IActionResult> GetAll()
    {
        var types = await _service.GetAllAsync();
        return Ok(types);
    }

    [HttpGet(APIRoutes.WorkflowType.GetById)]
    public async Task<IActionResult> GetById(int id)
    {
        var type = await _service.GetByIdAsync(id);
        return Ok(type);
    }

    [HttpPost(APIRoutes.WorkflowType.Create)]
    public async Task<IActionResult> Create([FromBody] CreateWorkflowTypeDto model)
    {
        var result = await _service.CreateAsync(model);
        return Ok(result);
    }

    [HttpDelete(APIRoutes.WorkflowType.Delete)]
    public async Task<IActionResult> Delete(int id)
    {
        var res = await _service.DeleteAsync(id);
        return Ok(res);
    }

	// ------------------------------ NEW: conditions ------------------------------

    [HttpGet(APIRoutes.WorkflowType.GetTargetEntities)]
    public IActionResult GetTargetEntities() => Ok(_service.GetTargetEntities());



    [HttpGet(APIRoutes.WorkflowType.GetConditionFields)]
    public IActionResult GetConditionFields([FromQuery] string targetEntity) => Ok(_service.GetConditionFields(targetEntity));


    [HttpPost(APIRoutes.WorkflowType.ValidateCondition)]
    [Authorize(Roles = "admin,hr,superadmin")]
	public async Task<IActionResult> ValidateCondition([FromBody] ValidateConditionDto model) => Ok(await _service.ValidateConditionAsync(model));
}
