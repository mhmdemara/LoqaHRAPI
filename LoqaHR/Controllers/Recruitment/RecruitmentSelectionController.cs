using System.Threading.Tasks;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Services.Extensions;
using LoqaHR.Services.Recruitment;
using LoqaHRAPI.Routes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LoqaHRAPI.Controllers;

/// <summary>
/// Recruitment batch 2: screening, interviews, assessments, final selection and offers (internal users).
/// Access rules are inside the services (team / hiring manager / interview panel).
/// </summary>
[Authorize]
[ApiController]
public class RecruitmentSelectionController : BaseController
{
    private readonly IScreeningRepo _screening;
    private readonly IInterviewRepo _interviews;
    private readonly IAssessmentRepo _assessments;
    private readonly ISelectionRepo _selection;
    private readonly IOfferRepo _offers;

    public RecruitmentSelectionController(IScreeningRepo screening, IInterviewRepo interviews, IAssessmentRepo assessments, ISelectionRepo selection, IOfferRepo offers)
    {
        _screening = screening;
        _interviews = interviews;
        _assessments = assessments;
        _selection = selection;
        _offers = offers;
    }

    private int Me => HttpContext.GetUserId();

    // ------------------------------------------------------------------ setup

    [HttpGet(APIRoutes.RecruitmentRoutes.ScreeningTemplates)]
    public async Task<IActionResult> ScreeningTemplates() => Result(await _screening.GetTemplates());

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveScreeningTemplate)]
    public async Task<IActionResult> SaveScreeningTemplate([FromBody] ScreeningTemplateDto model) => Result(await _screening.SaveTemplate(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.DeleteScreeningTemplate)]
    public async Task<IActionResult> DeleteScreeningTemplate(int id) => Result(await _screening.DeleteTemplate(Me, id));

    [HttpGet(APIRoutes.RecruitmentRoutes.OfferTemplates)]
    public async Task<IActionResult> OfferTemplates() => Result(await _offers.GetTemplates());

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveOfferTemplate)]
    public async Task<IActionResult> SaveOfferTemplate([FromBody] OfferTemplateDto model) => Result(await _offers.SaveTemplate(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.DeleteOfferTemplate)]
    public async Task<IActionResult> DeleteOfferTemplate(int id) => Result(await _offers.DeleteTemplate(Me, id));

    [HttpGet(APIRoutes.RecruitmentRoutes.OfferPlaceholders)]
    public IActionResult OfferPlaceholders() => Result(ResponseDTO.Succeeded("Done", OfferLetter.Placeholders));

    // ------------------------------------------------------------------ screening

    [HttpGet(APIRoutes.RecruitmentRoutes.GetScreening)]
    public async Task<IActionResult> GetScreening(int applicationId) => Result(await _screening.GetForm(Me, applicationId));

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveScreening)]
    public async Task<IActionResult> SaveScreening([FromBody] SaveScreeningDto model) => Result(await _screening.Save(Me, model));

    // ------------------------------------------------------------------ interviews

    [HttpGet(APIRoutes.RecruitmentRoutes.ApplicationInterviews)]
    public async Task<IActionResult> ApplicationInterviews(int applicationId) => Result(await _interviews.ForApplication(Me, applicationId));

    [HttpGet(APIRoutes.RecruitmentRoutes.MyInterviews)]
    public async Task<IActionResult> MyInterviews([FromQuery] string? filter) => Result(await _interviews.MyInterviews(Me, filter));

    [HttpGet(APIRoutes.RecruitmentRoutes.GetInterview)]
    public async Task<IActionResult> GetInterview(int id) => Result(await _interviews.Get(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.ScheduleInterview)]
    public async Task<IActionResult> ScheduleInterview([FromBody] ScheduleInterviewDto model) => Result(await _interviews.Schedule(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.InterviewStatus)]
    public async Task<IActionResult> InterviewStatus(int id, [FromBody] InterviewStatusDto model) => Result(await _interviews.ChangeStatus(Me, id, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.RemindEvaluators)]
    public async Task<IActionResult> RemindEvaluators(int id) => Result(await _interviews.RemindEvaluators(Me, id));

    [HttpGet(APIRoutes.RecruitmentRoutes.GetEvaluation)]
    public async Task<IActionResult> GetEvaluation(int id, [FromQuery] int? evaluatorId) => Result(await _interviews.GetEvaluationForm(Me, id, evaluatorId));

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveEvaluation)]
    public async Task<IActionResult> SaveEvaluation([FromBody] SaveInterviewEvaluationDto model) => Result(await _interviews.SaveEvaluation(Me, model));

    // ------------------------------------------------------------------ assessments

    [HttpGet(APIRoutes.RecruitmentRoutes.ApplicationAssessments)]
    public async Task<IActionResult> ApplicationAssessments(int applicationId) => Result(await _assessments.ForApplication(Me, applicationId));

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveAssessment)]
    public async Task<IActionResult> SaveAssessment([FromBody] AssessmentDto model) => Result(await _assessments.Save(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.DeleteAssessment)]
    public async Task<IActionResult> DeleteAssessment(int id) => Result(await _assessments.Delete(Me, id));

    // ------------------------------------------------------------------ selection

    [HttpGet(APIRoutes.RecruitmentRoutes.SelectionBoard)]
    public async Task<IActionResult> SelectionBoard(int jobOpeningId) => Result(await _selection.Board(Me, jobOpeningId));

    [HttpGet(APIRoutes.RecruitmentRoutes.GetRecommendation)]
    public async Task<IActionResult> GetRecommendation(int id) => Result(await _selection.Get(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveRecommendation)]
    public async Task<IActionResult> SaveRecommendation([FromBody] SaveRecommendationDto model) => Result(await _selection.Save(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.SubmitRecommendation)]
    public async Task<IActionResult> SubmitRecommendation(int id) => Result(await _selection.Submit(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.CancelRecommendation)]
    public async Task<IActionResult> CancelRecommendation(int id, [FromBody] RecReasonDto model) => Result(await _selection.Cancel(Me, id, model?.Reason));

    // ------------------------------------------------------------------ offers

    [HttpGet(APIRoutes.RecruitmentRoutes.GetOffers)]
    public async Task<IActionResult> GetOffers([FromQuery] OfferFilterDto filter) => Result(await _offers.GetList(Me, filter));

    [HttpGet(APIRoutes.RecruitmentRoutes.GetOffer)]
    public async Task<IActionResult> GetOffer(int id) => Result(await _offers.Get(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.CreateOffer)]
    public async Task<IActionResult> CreateOffer([FromBody] CreateOfferDto model) => Result(await _offers.Create(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveOffer)]
    public async Task<IActionResult> SaveOffer([FromBody] SaveOfferDto model) => Result(await _offers.Save(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.SubmitOffer)]
    public async Task<IActionResult> SubmitOffer(int id) => Result(await _offers.Submit(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.SendOffer)]
    public async Task<IActionResult> SendOffer(int id) => Result(await _offers.Send(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.ReviseOffer)]
    public async Task<IActionResult> ReviseOffer(int id, [FromBody] RecReasonDto model) => Result(await _offers.Revise(Me, id, model?.Reason));

    [HttpPost(APIRoutes.RecruitmentRoutes.WithdrawOffer)]
    public async Task<IActionResult> WithdrawOffer(int id, [FromBody] RecReasonDto model) => Result(await _offers.Withdraw(Me, id, model?.Reason));

    [HttpGet(APIRoutes.RecruitmentRoutes.OfferLetter)]
    public async Task<IActionResult> OfferLetterView(int id, [FromQuery] string? lang, [FromQuery] int? version) => Result(await _offers.Letter(Me, id, lang, version));

    private IActionResult Result(ResponseDTO response)
        => response.IsSuccess ? Ok(response) : BadRequest(response);
}
