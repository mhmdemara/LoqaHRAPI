using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Services.Recruitment;
using LoqaHRAPI.Extensions;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;

/// <summary>
/// Public careers portal. Job pages and the login are anonymous (company from the URL);
/// "me" endpoints need a candidate token (scheme "Candidate") and the TenantId header must be the
/// company of the token (the API middleware uses that header to choose the tenant).
/// </summary>
[ApiController]
public class CareersPortalController : BaseController
{
    private readonly IPortalRepo _portal;
    private readonly ICandidateTokenService _tokens;
    private readonly IOfferRepo _offers;
    private readonly IInterviewRepo _interviews;
    private readonly IPreEmploymentRepo _pre;
    private readonly IOnboardingRepo _onboarding;

    public CareersPortalController(IPortalRepo portal, ICandidateTokenService tokens, IOfferRepo offers, IInterviewRepo interviews, IPreEmploymentRepo pre, IOnboardingRepo onboarding)
    {
        _portal = portal;
        _tokens = tokens;
        _offers = offers;
        _interviews = interviews;
        _pre = pre;
        _onboarding = onboarding;
    }

    // ------------------------------------------------------------------ batch 3

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpGet(APIRoutes.RecruitmentRoutes.PortalPreEmployment)]
    public async Task<IActionResult> PreEmployment() => await AsCandidate(me => _pre.PortalList(me));

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpPost(APIRoutes.RecruitmentRoutes.PortalPreEmploymentUpload)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> PreEmploymentUpload(int itemId, IFormFile file)
    {
        if (file == null) return Result(ResponseDTO.Error("Select a file"));
        return await AsCandidate(async me =>
        {
            await using var s = file.OpenReadStream();
            return await _pre.PortalUpload(me, itemId, s, file.FileName, file.Length);
        });
    }

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpGet(APIRoutes.RecruitmentRoutes.PortalOnboarding)]
    public async Task<IActionResult> Onboarding() => await AsCandidate(me => _onboarding.PortalGet(me));

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpPost(APIRoutes.RecruitmentRoutes.PortalOnboardingConfirm)]
    public async Task<IActionResult> OnboardingConfirm(int id) => await AsCandidate(me => _onboarding.PortalConfirm(me, id));

    // ------------------------------------------------------------------ batch 2

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpGet(APIRoutes.RecruitmentRoutes.PortalOffer)]
    public async Task<IActionResult> Offer(int id) => await AsCandidate(me => _offers.PortalGet(me, id));

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpPost(APIRoutes.RecruitmentRoutes.PortalOfferRespond)]
    public async Task<IActionResult> RespondOffer(int id, [FromBody] OfferResponseDto model) =>
        await AsCandidate(me => _offers.PortalRespond(me, id, model, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString()));

    /// <summary>Calendar file of an interview: public, protected by the signature of the link.</summary>
    [AllowAnonymous]
    [HttpGet(APIRoutes.RecruitmentRoutes.InterviewCalendar)]
    public async Task<IActionResult> InterviewCalendar(int id, [FromQuery] string? s)
    {
        var f = await _interviews.CalendarFile(id, s);
        if (f == null) return NotFound();
        return File(System.Text.Encoding.UTF8.GetBytes(f.Value.Content), "text/calendar; charset=utf-8", f.Value.FileName);
    }

    // ------------------------------------------------------------------ anonymous

    [AllowAnonymous]
    [HttpGet(APIRoutes.RecruitmentRoutes.PortalCompany)]
    public async Task<IActionResult> Company(string company) => Result(await _portal.GetCompany(company));

    [AllowAnonymous]
    [HttpGet(APIRoutes.RecruitmentRoutes.PortalFilters)]
    public async Task<IActionResult> Filters(string company) => Result(await _portal.GetFilters(company));

    [AllowAnonymous]
    [HttpGet(APIRoutes.RecruitmentRoutes.PortalJobs)]
    public async Task<IActionResult> Jobs(string company, [FromQuery] PortalJobFilterDto filter) => Result(await _portal.GetJobs(company, filter, OptionalCandidate()));

    [AllowAnonymous]
    [HttpGet(APIRoutes.RecruitmentRoutes.PortalJob)]
    public async Task<IActionResult> Job(string company, string reference) => Result(await _portal.GetJob(company, reference, OptionalCandidate()));

    [AllowAnonymous]
    [HttpPost(APIRoutes.RecruitmentRoutes.PortalRequestCode)]
    public async Task<IActionResult> RequestCode(string company, [FromBody] RequestCodeDto model) => Result(await _portal.RequestCode(company, model));

    [AllowAnonymous]
    [HttpPost(APIRoutes.RecruitmentRoutes.PortalVerifyCode)]
    public async Task<IActionResult> VerifyCode(string company, [FromBody] VerifyCodeDto model) => Result(await _portal.VerifyCode(company, model));

    // ------------------------------------------------------------------ candidate

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpGet(APIRoutes.RecruitmentRoutes.PortalProfile)]
    public async Task<IActionResult> GetProfile() => await AsCandidate(me => _portal.GetProfile(me));

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpPost(APIRoutes.RecruitmentRoutes.PortalProfile)]
    public async Task<IActionResult> SaveProfile([FromBody] CandidateProfileDto model) => await AsCandidate(me => _portal.SaveProfile(me, model));

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpPost(APIRoutes.RecruitmentRoutes.PortalUploadFile)]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> UploadFile([FromForm] RecruitmentFileCategory category, IFormFile file)
    {
        if (file == null) return Result(ResponseDTO.Error("Select a file"));
        return await AsCandidate(async me =>
        {
            await using var s = file.OpenReadStream();
            return await _portal.UploadFile(me, category, s, file.FileName, file.Length);
        });
    }

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpGet(APIRoutes.RecruitmentRoutes.PortalDownloadFile)]
    public async Task<IActionResult> DownloadFile(int id)
    {
        var me = Candidate();
        if (me == null) return Unauthorized();
        if (!TenantMatches(me)) return Result(ResponseDTO.Error("Tenant mismatch"));
        var f = await _portal.DownloadFile(me, id);
        if (f == null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(f.Value.Content, f.Value.File.ContentType, f.Value.File.FileName);
    }

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpPost(APIRoutes.RecruitmentRoutes.PortalDeleteFile)]
    public async Task<IActionResult> DeleteFile(int id) => await AsCandidate(me => _portal.DeleteFile(me, id));

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpPost(APIRoutes.RecruitmentRoutes.PortalApply)]
    public async Task<IActionResult> Apply([FromBody] PortalApplyDto model) => await AsCandidate(me => _portal.Apply(me, model));

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpGet(APIRoutes.RecruitmentRoutes.PortalApplications)]
    public async Task<IActionResult> Applications() => await AsCandidate(me => _portal.MyApplications(me));

    [Authorize(AuthenticationSchemes = CandidateAuthenticationHandler.SchemeName)]
    [HttpPost(APIRoutes.RecruitmentRoutes.PortalWithdraw)]
    public async Task<IActionResult> Withdraw(int id, [FromBody] RecReasonDto model) => await AsCandidate(me => _portal.Withdraw(me, id, model?.Reason));

    // ------------------------------------------------------------------ helpers

    private async Task<IActionResult> AsCandidate(System.Func<CandidateIdentity, Task<ResponseDTO>> action)
    {
        var me = Candidate();
        if (me == null) return Unauthorized();
        if (!TenantMatches(me)) return Result(ResponseDTO.Error("Tenant mismatch"));
        return Result(await action(me));
    }

    private CandidateIdentity? Candidate()
    {
        var u = HttpContext.User;
        if (u?.Identity?.IsAuthenticated != true || u.FindFirst(CandidateTokenService.ClaimType)?.Value != CandidateTokenService.TypeValue) return null;
        if (!int.TryParse(u.FindFirst(CandidateTokenService.ClaimCandidateId)?.Value, out var cid)) return null;
        if (!int.TryParse(u.FindFirst(CandidateTokenService.ClaimTenantId)?.Value, out var tid)) return null;
        return new CandidateIdentity { CandidateId = cid, TenantId = tid, Email = u.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value ?? "" };
    }

    /// <summary>The API middleware picks the tenant from this header: it must be the company of the token.</summary>
    private bool TenantMatches(CandidateIdentity me)
    {
        var h = Request.Headers["TenantId"].FirstOrDefault();
        return int.TryParse(h, out var t) && t == me.TenantId;
    }

    /// <summary>Anonymous job pages show "already applied" when a valid candidate token is sent.</summary>
    private CandidateIdentity? OptionalCandidate()
    {
        var token = CandidateAuthenticationHandler.ReadBearer(Request);
        return token == null ? null : _tokens.Validate(token);
    }

    private IActionResult Result(ResponseDTO response)
        => response.IsSuccess ? Ok(response) : BadRequest(response);
}
