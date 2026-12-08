using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Recruitment;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;

/// <summary>
/// Recruitment (internal users). Access rules are inside the services (recruitment team = admin /
/// superadmin / hr / recruiter, managers for their requisitions, hiring managers for their openings).
/// </summary>
[Authorize]
[ApiController]
public class RecruitmentController : BaseController
{
    private readonly RecruitmentCore _core;
    private readonly IRequisitionRepo _requisitions;
    private readonly IJobOpeningRepo _openings;
    private readonly ICandidateRepo _candidates;
    private readonly IApplicationRepo _applications;
    private readonly IRecruitmentDocumentsRepo _documents;
    private readonly IReportsRepo _reports;

    public RecruitmentController(RecruitmentCore core, IRequisitionRepo requisitions, IJobOpeningRepo openings, ICandidateRepo candidates,
        IApplicationRepo applications, IRecruitmentDocumentsRepo documents, IReportsRepo reports)
    {
        _core = core;
        _requisitions = requisitions;
        _openings = openings;
        _candidates = candidates;
        _applications = applications;
        _documents = documents;
        _reports = reports;
    }

    private int Me => HttpContext.GetUserId();

    // ------------------------------------------------------------------ shared

    [HttpGet(APIRoutes.RecruitmentRoutes.Lookups)]
    public async Task<IActionResult> Lookups() => Result(ResponseDTO.Succeeded("Done", await _core.LookupsAsync()));

    [HttpGet(APIRoutes.RecruitmentRoutes.SearchUsers)]
    public async Task<IActionResult> SearchUsers([FromQuery] string? search) => Result(ResponseDTO.Succeeded("Done", await _core.SearchUsersAsync(search)));

    /// <summary>What the current user can do (used by the menu and the screens).</summary>
    [HttpGet(APIRoutes.RecruitmentRoutes.Access)]
    public async Task<IActionResult> Access()
    {
        var scope = await _core.ScopeAsync(Me);
        return Result(ResponseDTO.Succeeded("Done", new
        {
            scope.IsHrAdmin,
            scope.IsRecruiter,
            scope.IsTeam,
            CanCreateRequisition = await _requisitions.CanCreateAsync(Me)
        }));
    }

    // ------------------------------------------------------------------ requisitions

    [HttpGet(APIRoutes.RecruitmentRoutes.GetRequisitions)]
    public async Task<IActionResult> GetRequisitions([FromQuery] RequisitionFilterDto filter) => Result(await _requisitions.GetList(Me, filter));

    [HttpGet(APIRoutes.RecruitmentRoutes.GetRequisition)]
    public async Task<IActionResult> GetRequisition(int id) => Result(await _requisitions.Get(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.CheckRequisitionBudget)]
    public async Task<IActionResult> CheckRequisitionBudget([FromBody] SaveRequisitionDto model) => Result(await _requisitions.CheckBudget(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveRequisition)]
    public async Task<IActionResult> SaveRequisition([FromBody] SaveRequisitionDto model) => Result(await _requisitions.Save(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.SubmitRequisition)]
    public async Task<IActionResult> SubmitRequisition(int id) => Result(await _requisitions.Submit(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.CancelRequisition)]
    public async Task<IActionResult> CancelRequisition(int id, [FromBody] RecReasonDto model) => Result(await _requisitions.Cancel(Me, id, model?.Reason));

    [HttpPost(APIRoutes.RecruitmentRoutes.CloseRequisition)]
    public async Task<IActionResult> CloseRequisition(int id, [FromBody] RecReasonDto model) => Result(await _requisitions.Close(Me, id, model?.Reason));

    [HttpPost(APIRoutes.RecruitmentRoutes.DeleteRequisition)]
    public async Task<IActionResult> DeleteRequisition(int id) => Result(await _requisitions.Delete(Me, id));

    // ------------------------------------------------------------------ openings

    [HttpGet(APIRoutes.RecruitmentRoutes.GetOpenings)]
    public async Task<IActionResult> GetOpenings([FromQuery] JobOpeningFilterDto filter) => Result(await _openings.GetList(Me, filter));

    [HttpGet(APIRoutes.RecruitmentRoutes.GetOpening)]
    public async Task<IActionResult> GetOpening(int id) => Result(await _openings.Get(Me, id));

    [HttpGet(APIRoutes.RecruitmentRoutes.OpeningFromRequisition)]
    public async Task<IActionResult> OpeningFromRequisition(int requisitionId) => Result(await _openings.FromRequisition(Me, requisitionId));

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveOpening)]
    public async Task<IActionResult> SaveOpening([FromBody] SaveJobOpeningDto model) => Result(await _openings.Save(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.ApproveOpening)]
    public async Task<IActionResult> ApproveOpening(int id) => Result(await _openings.Approve(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.PublishOpening)]
    public async Task<IActionResult> PublishOpening(int id) => Result(await _openings.Publish(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.HoldOpening)]
    public async Task<IActionResult> HoldOpening(int id, [FromBody] RecReasonDto model) => Result(await _openings.Hold(Me, id, model?.Reason));

    [HttpPost(APIRoutes.RecruitmentRoutes.ResumeOpening)]
    public async Task<IActionResult> ResumeOpening(int id) => Result(await _openings.Resume(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.ExtendOpening)]
    public async Task<IActionResult> ExtendOpening(int id, [FromBody] ExtendJobOpeningDto model) => Result(await _openings.Extend(Me, id, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.CloseOpening)]
    public async Task<IActionResult> CloseOpening(int id, [FromBody] RecReasonDto model) => Result(await _openings.Close(Me, id, model?.Reason));

    [HttpPost(APIRoutes.RecruitmentRoutes.CancelOpening)]
    public async Task<IActionResult> CancelOpening(int id, [FromBody] RecReasonDto model) => Result(await _openings.Cancel(Me, id, model?.Reason));

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveOpeningChannel)]
    public async Task<IActionResult> SaveOpeningChannel(int id, [FromBody] JobOpeningChannelDto model) => Result(await _openings.SaveChannel(Me, id, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.RemoveOpeningChannel)]
    public async Task<IActionResult> RemoveOpeningChannel(int id, int channelId) => Result(await _openings.RemoveChannel(Me, id, channelId));

    // ------------------------------------------------------------------ candidates

    [HttpGet(APIRoutes.RecruitmentRoutes.GetCandidates)]
    public async Task<IActionResult> GetCandidates([FromQuery] CandidateFilterDto filter) => Result(await _candidates.GetList(Me, filter));

    [HttpGet(APIRoutes.RecruitmentRoutes.GetCandidate)]
    public async Task<IActionResult> GetCandidate(int id) => Result(await _candidates.Get(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveCandidate)]
    public async Task<IActionResult> SaveCandidate([FromBody] CandidateProfileDto model) => Result(await _candidates.Save(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.AddApplication)]
    public async Task<IActionResult> AddApplication([FromBody] AddApplicationDto model) => Result(await _candidates.AddApplication(Me, model));

    // ------------------------------------------------------------------ applications

    [HttpGet(APIRoutes.RecruitmentRoutes.GetApplications)]
    public async Task<IActionResult> GetApplications([FromQuery] ApplicationFilterDto filter) => Result(await _applications.GetList(Me, filter));

    [HttpGet(APIRoutes.RecruitmentRoutes.GetApplication)]
    public async Task<IActionResult> GetApplication(int id) => Result(await _applications.Get(Me, id));

    [HttpGet(APIRoutes.RecruitmentRoutes.StageCounts)]
    public async Task<IActionResult> StageCounts(int jobOpeningId) => Result(await _applications.StageCounts(Me, jobOpeningId));

    [HttpPost(APIRoutes.RecruitmentRoutes.ChangeStage)]
    public async Task<IActionResult> ChangeStage([FromBody] ChangeStageDto model) => Result(await _applications.ChangeStage(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.AddNote)]
    public async Task<IActionResult> AddNote(int id, [FromBody] AddNoteDto model) => Result(await _applications.AddNote(Me, id, model));

    // ------------------------------------------------------------------ files

    [HttpPost(APIRoutes.RecruitmentRoutes.UploadFile)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadFile([FromForm] RecruitmentEntity entity, [FromForm] int entityId, [FromForm] RecruitmentFileCategory category, IFormFile file)
    {
        if (file == null) return Result(ResponseDTO.Error("Select a file"));
        await using var s = file.OpenReadStream();
        return Result(await _documents.Upload(Me, entity, entityId, category, s, file.FileName, file.Length));
    }

    [HttpGet(APIRoutes.RecruitmentRoutes.DownloadFile)]
    public async Task<IActionResult> DownloadFile(int id)
    {
        var f = await _documents.Download(Me, id);
        if (f == null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(f.Value.Content, f.Value.File.ContentType, f.Value.File.FileName);
    }

    [HttpPost(APIRoutes.RecruitmentRoutes.DeleteFile)]
    public async Task<IActionResult> DeleteFile(int id) => Result(await _documents.Delete(Me, id));

    // ------------------------------------------------------------------ reports
    [HttpGet(APIRoutes.RecruitmentRoutes.Dashboard)]
    public async Task<IActionResult> Dashboard([FromQuery] ReportFilterDto filter) => Result(await _reports.Dashboard(Me, filter));

    [HttpGet(APIRoutes.RecruitmentRoutes.ReportRows)]
    public async Task<IActionResult> ReportRows(string kind, [FromQuery] ReportFilterDto filter) => Result(await _reports.Rows(Me, kind, filter));

    private IActionResult Result(ResponseDTO response)
        => response.IsSuccess ? Ok(response) : BadRequest(response);
}
