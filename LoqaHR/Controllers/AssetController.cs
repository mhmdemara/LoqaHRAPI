using LoqaHR.Access;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.AssetDtos;
using LoqaHR.Services.Asset;
using LoqaHR.Services.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// Fixed assets (D365 master). Before, this controller had [Authorize] commented out: anyone could read
    /// every asset and post assets into the database without signing in.
    /// </summary>
    [Authorize]
    [ApiController]
    public class AssetController : BaseController
    {
        /// <summary>Roles that can read every asset and request asset edits.</summary>
        private const string AssetManagers = "superadmin,admin,ITSupport";
        /// <summary>Roles that can read every asset (and anyone's assets by e-mail).</summary>
        private const string AssetReaders = "superadmin,admin,ITSupport,hr,HISAPI";

        private readonly IAssetService _service;

        public AssetController(IAssetService service)
        {
            _service = service;
        }

        private bool CanSeeAll => AssetReaders.Split(',').Any(User.IsInRole);
        private bool IsAdmin => User.IsInRole(UserRoles.Admin) || User.IsInRole(UserRoles.SuperAdmin);

        private IActionResult Result(ResponseDTO r) => r.IsSuccess ? Ok(r) : BadRequest(r);

        /// <summary>
        /// All assets, or with ?email= the assets of that employee (looked up by the employee code of the user
        /// with that e-mail). Employees without an asset role always get their own assets.
        /// </summary>
        [HttpGet(APIRoutes.AssetRoute.GetAll)]
        public async Task<IActionResult> GetAll([FromQuery] AssetFilterDto filter)
            => Result(await _service.GetAll(filter, HttpContext.GetUserId(), CanSeeAll));

        [HttpGet(APIRoutes.AssetRoute.GetRequestById)]
        public async Task<IActionResult> GetRequestById(string Id)
            => Result(await _service.GetById(Id, HttpContext.GetUserId(), CanSeeAll));

        /// <summary>Asset push from D365 (upsert by AssetId).</summary>
        [Authorize(Roles = "superadmin,admin,hr,HISAPI,ITSupport")]
        [HttpPost(APIRoutes.AssetRoute.CreateFromERP)]
        public async Task<IActionResult> CreateFromERP([FromBody] AssetDto vm)
            => Ok(await _service.CreateFromERP(vm, HttpContext.GetUserId()));

        /// <summary>Requests an edit of every field except the asset number (and the financial fields). Goes through the approval workflow.</summary>
        [Authorize(Roles = AssetManagers)]
        [HttpPost(APIRoutes.AssetRoute.RequestUpdate)]
        public async Task<IActionResult> RequestUpdate([FromBody] AssetUpdateRequestDto request)
            => Result(await _service.RequestUpdate(request, HttpContext.GetUserId()));

        [Authorize(Roles = AssetManagers)]
        [HttpPost(APIRoutes.AssetRoute.CancelRequest)]
        public async Task<IActionResult> CancelRequest(int id)
            => Result(await _service.CancelRequest(id, HttpContext.GetUserId(), IsAdmin));

        [Authorize(Roles = AssetReaders)]
        [HttpGet(APIRoutes.AssetRoute.ChangeRequests)]
        public async Task<IActionResult> ChangeRequests([FromQuery] string? assetId, [FromQuery] RequestStatus? status)
            => Result(await _service.ChangeRequests(assetId, status));

        /// <summary>
        /// Asset change requests waiting for the approver with this e-mail (steps assigned to him, to his roles,
        /// or delegated to him). Without asset roles, only your own e-mail is allowed.
        /// Approve / reject with the workflow endpoints using StepId.
        /// </summary>
        [HttpGet(APIRoutes.AssetRoute.PendingApproval)]
        public async Task<IActionResult> PendingApproval([FromQuery] string? approverEmail, [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 25)
            => Result(await _service.PendingByApproverEmail(approverEmail, HttpContext.GetUserId(), CanSeeAll, pageIndex, pageSize));

        [HttpGet(APIRoutes.AssetRoute.Classifications)]
        public async Task<IActionResult> Classifications()
            => Result(await _service.Classifications());

        /// <summary>Reads the assets from D365 now (the job "erp-assets-sync" does it every night).</summary>
        [Authorize(Roles = AssetManagers)]
        [HttpPost(APIRoutes.AssetRoute.SyncFromErp)]
        public async Task<IActionResult> SyncFromErp()
            => Result(await _service.SyncFromErp(HttpContext.GetUserId()));
    }
}
