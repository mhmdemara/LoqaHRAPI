using System.Threading.Tasks;
using LoqaHR.Access;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Workflow;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;

/// <summary>NEW: approval delegation. Employees manage their own delegations, HR / admin manage everyone's.</summary>
[ApiController]
[Authorize]
public class WorkflowDelegationController : BaseController
{
	private const string Base = "api/v1/WorkflowDelegation/";
	private readonly IWorkflowDelegationService _service;

	public WorkflowDelegationController(IWorkflowDelegationService service)
	{
		_service = service;
	}

	[HttpGet(Base + "getMyDelegations")]
	public async Task<IActionResult> GetMyDelegations() => Result(await _service.GetMyDelegations(HttpContext.GetUserId()));

	[HttpGet(Base + "getAll")]
	[Authorize(Roles = "admin,hr,superadmin")]
	public async Task<IActionResult> GetAll([FromQuery] WorkflowDelegationFilterDto filter) => Result(await _service.GetAll(filter));

	[HttpPost(Base + "create")]
	public async Task<IActionResult> Create([FromBody] CreateWorkflowDelegationDto model)
		=> Result(await _service.Create(HttpContext.GetUserId(), IsHr(), model));

	[HttpPost(Base + "revoke/{id}")]
	public async Task<IActionResult> Revoke(int id) => Result(await _service.Revoke(HttpContext.GetUserId(), IsHr(), id));

	[HttpGet(Base + "searchUsers")]
	public async Task<IActionResult> SearchUsers([FromQuery] string? search) => Result(await _service.SearchUsers(search));

	private bool IsHr() => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);

	private IActionResult Result(ResponseDTO response) => response.IsSuccess ? Ok(response) : BadRequest(response);
}
