using LoqaHR.Access;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Dtos.Employee;
using LoqaHR.Services.Employee;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>Promotions, terminations, rehires (HR; a manager can request a promotion for a direct report).</summary>
    [Authorize]
    [ApiController]
    public class EmployeeActionController : BaseController
    {
        private readonly IEmployeeActionService _service;

        public EmployeeActionController(IEmployeeActionService service)
        {
            _service = service;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);

        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        /// <summary>?kind=Promotion|Termination|Rehire&amp;status&amp;userId</summary>
        [HttpGet(APIRoutes.EmployeeActionRoute.List)]
        public async Task<IActionResult> List([FromQuery] EmployeeActionKind? kind, [FromQuery] RequestStatus? status, [FromQuery] int? userId) =>
            Result(await _service.GetList(HttpContext.GetUserId(), IsHr, kind, status, userId));

        [HttpGet(APIRoutes.EmployeeActionRoute.EmployeeJob)]
        public async Task<IActionResult> EmployeeJob([FromQuery] int userId) => Result(await _service.GetEmployeeJob(userId, HttpContext.GetUserId(), IsHr));

        [HttpPost(APIRoutes.EmployeeActionRoute.Create)]
        public async Task<IActionResult> Create([FromBody] CreateEmployeeAction request) => Result(await _service.Create(request, HttpContext.GetUserId(), IsHr));

        [HttpPost(APIRoutes.EmployeeActionRoute.Cancel)]
        public async Task<IActionResult> Cancel([FromBody] int id) => Result(await _service.Cancel(id, HttpContext.GetUserId(), IsHr));
    }

    /// <summary>Leaving employees: overview, exit interview, handover tasks.</summary>
    [Authorize]
    [ApiController]
    public class ExitController : BaseController
    {
        private readonly IExitService _service;

        public ExitController(IExitService service)
        {
            _service = service;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);

        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        /// <summary>HR: everyone; manager: his team. ?includePast=true for the last 6 months.</summary>
        [HttpGet(APIRoutes.ExitRoute.Leavers)]
        public async Task<IActionResult> Leavers([FromQuery] bool includePast = false) => Result(await _service.GetLeavers(HttpContext.GetUserId(), IsHr, includePast));

        [HttpGet(APIRoutes.ExitRoute.Interviews)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Interviews([FromQuery] ExitInterviewStatus? status) => Result(await _service.GetExitInterviews(status));

        [HttpGet(APIRoutes.ExitRoute.MyInterview)]
        public async Task<IActionResult> MyInterview() => Result(await _service.GetMyExitInterview(HttpContext.GetUserId()));

        [HttpPost(APIRoutes.ExitRoute.SubmitInterview)]
        public async Task<IActionResult> SubmitInterview([FromBody] SubmitExitInterview request) =>
            Result(await _service.SubmitExitInterview(request, HttpContext.GetUserId(), IsHr));

        [HttpPost(APIRoutes.ExitRoute.SkipInterview)]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> SkipInterview([FromBody] int id) => Result(await _service.SkipExitInterview(id, HttpContext.GetUserId()));

        [HttpGet(APIRoutes.ExitRoute.Handover)]
        public async Task<IActionResult> Handover([FromQuery] int userId) => Result(await _service.GetHandover(userId, HttpContext.GetUserId(), IsHr));

        [HttpGet(APIRoutes.ExitRoute.MyHandover)]
        public async Task<IActionResult> MyHandover() => Result(await _service.GetMyHandover(HttpContext.GetUserId()));

        [HttpPost(APIRoutes.ExitRoute.SaveHandover)]
        public async Task<IActionResult> SaveHandover([FromBody] SaveHandoverTask request) => Result(await _service.SaveHandover(request, HttpContext.GetUserId(), IsHr));

        [HttpPost(APIRoutes.ExitRoute.SetHandoverStatus)]
        public async Task<IActionResult> SetHandoverStatus([FromBody] SetHandoverStatus request) =>
            Result(await _service.SetHandoverStatus(request, HttpContext.GetUserId(), IsHr));

        [HttpPost(APIRoutes.ExitRoute.DeleteHandover)]
        public async Task<IActionResult> DeleteHandover([FromBody] int id) => Result(await _service.DeleteHandover(id, HttpContext.GetUserId(), IsHr));
    }

    /// <summary>Provisioning requests (devices, accounts, access) and the items each team handles.</summary>
    [Authorize]
    [ApiController]
    public class ProvisioningController : BaseController
    {
        private readonly IProvisioningService _service;

        public ProvisioningController(IProvisioningService service)
        {
            _service = service;
        }

        private bool IsHr => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.HR) || User.IsInRole(UserRoles.SuperAdmin);

        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        [HttpGet(APIRoutes.ProvisioningRoute.Requests)]
        public async Task<IActionResult> Requests([FromQuery] RequestStatus? status) => Result(await _service.GetRequests(HttpContext.GetUserId(), IsHr, status));

        /// <summary>Items for my team (onboarding party assignee) or every item for HR.</summary>
        [HttpGet(APIRoutes.ProvisioningRoute.MyItems)]
        public async Task<IActionResult> MyItems([FromQuery] bool openOnly = true) => Result(await _service.GetMyItems(HttpContext.GetUserId(), IsHr, openOnly));

        [HttpPost(APIRoutes.ProvisioningRoute.Create)]
        public async Task<IActionResult> Create([FromBody] CreateProvisioningRequest request) => Result(await _service.Create(request, HttpContext.GetUserId(), IsHr));

        [HttpPost(APIRoutes.ProvisioningRoute.Cancel)]
        public async Task<IActionResult> Cancel([FromBody] int id) => Result(await _service.Cancel(id, HttpContext.GetUserId(), IsHr));

        [HttpPost(APIRoutes.ProvisioningRoute.UpdateItem)]
        public async Task<IActionResult> UpdateItem([FromBody] UpdateProvisioningItem request) => Result(await _service.UpdateItem(request, HttpContext.GetUserId(), IsHr));
    }
}
