using System.Collections.Generic;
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
/// Recruitment batch 3: pre-employment, hiring (ERP), onboarding, talent pool, message templates, reports.
/// Access rules are inside the services (HR / recruitment team / hiring manager / task owner).
/// </summary>
[Authorize]
[ApiController]
public class RecruitmentHiringController : BaseController
{
    private readonly IPreEmploymentRepo _pre;
    private readonly IHiringRepo _hiring;
    private readonly IOnboardingRepo _onboarding;
    private readonly ITalentPoolRepo _talent;
    private readonly IMessageTemplateRepo _messages;
    

    public RecruitmentHiringController(IPreEmploymentRepo pre, IHiringRepo hiring, IOnboardingRepo onboarding, ITalentPoolRepo talent, IMessageTemplateRepo messages)
    {
        _pre = pre;
        _hiring = hiring;
        _onboarding = onboarding;
        _talent = talent;
        _messages = messages;
    }

    private int Me => HttpContext.GetUserId();

    // ------------------------------------------------------------------ pre-employment
    [HttpGet(APIRoutes.RecruitmentRoutes.PreEmploymentTemplates)]
    public async Task<IActionResult> PreEmploymentTemplates() => Result(await _pre.GetTemplates());

    [HttpPost(APIRoutes.RecruitmentRoutes.SavePreEmploymentTemplate)]
    public async Task<IActionResult> SavePreEmploymentTemplate([FromBody] PreEmploymentTemplateDto model) => Result(await _pre.SaveTemplate(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.DeletePreEmploymentTemplate)]
    public async Task<IActionResult> DeletePreEmploymentTemplate(int id) => Result(await _pre.DeleteTemplate(Me, id));

    [HttpGet(APIRoutes.RecruitmentRoutes.PreEmployment)]
    public async Task<IActionResult> PreEmployment(int applicationId) => Result(await _pre.ForApplication(Me, applicationId));

    [HttpPost(APIRoutes.RecruitmentRoutes.StartPreEmployment)]
    public async Task<IActionResult> StartPreEmployment(int applicationId) => Result(await _pre.Start(Me, applicationId));

    [HttpPost(APIRoutes.RecruitmentRoutes.AddPreEmploymentItem)]
    public async Task<IActionResult> AddPreEmploymentItem([FromBody] AddPreEmploymentItemDto model) => Result(await _pre.AddItem(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.DeletePreEmploymentItem)]
    public async Task<IActionResult> DeletePreEmploymentItem(int id) => Result(await _pre.DeleteItem(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.ReviewPreEmploymentItem)]
    public async Task<IActionResult> ReviewPreEmploymentItem(int id, [FromBody] ReviewItemDto model) => Result(await _pre.Review(Me, id, model));

    // ------------------------------------------------------------------ hiring
    [HttpGet(APIRoutes.RecruitmentRoutes.GetHires)]
    public async Task<IActionResult> GetHires([FromQuery] HiringFilterDto filter) => Result(await _hiring.GetList(Me, filter));

    [HttpGet(APIRoutes.RecruitmentRoutes.HiringForApplication)]
    public async Task<IActionResult> HiringForApplication(int applicationId) => Result(await _hiring.ForApplication(Me, applicationId));

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveHiring)]
    public async Task<IActionResult> SaveHiring([FromBody] SaveHiringDto model) => Result(await _hiring.Save(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.SubmitHiring)]
    public async Task<IActionResult> SubmitHiring(int id) => Result(await _hiring.Submit(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.RetryHiring)]
    public async Task<IActionResult> RetryHiring(int id) => Result(await _hiring.Retry(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.CancelHiring)]
    public async Task<IActionResult> CancelHiring(int id, [FromBody] RecReasonDto model) => Result(await _hiring.Cancel(Me, id, model?.Reason));

    [HttpPost(APIRoutes.RecruitmentRoutes.CompleteHiring)]
    public async Task<IActionResult> CompleteHiring(int id, [FromBody] CompleteHiringDto model) => Result(await _hiring.CompleteManually(Me, id, model));

    // ------------------------------------------------------------------ onboarding
    [HttpGet(APIRoutes.RecruitmentRoutes.OnboardingTemplates)]
    public async Task<IActionResult> OnboardingTemplates() => Result(await _onboarding.GetTaskTemplates());

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveOnboardingTemplate)]
    public async Task<IActionResult> SaveOnboardingTemplate([FromBody] OnboardingTaskTemplateDto model) => Result(await _onboarding.SaveTaskTemplate(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.DeleteOnboardingTemplate)]
    public async Task<IActionResult> DeleteOnboardingTemplate(int id) => Result(await _onboarding.DeleteTaskTemplate(Me, id));

    [HttpGet(APIRoutes.RecruitmentRoutes.OnboardingAssignees)]
    public async Task<IActionResult> OnboardingAssignees() => Result(await _onboarding.GetAssignees());

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveOnboardingAssignees)]
    public async Task<IActionResult> SaveOnboardingAssignees([FromBody] List<PartyAssigneeDto> model) => Result(await _onboarding.SaveAssignees(Me, model ?? new()));

    [HttpGet(APIRoutes.RecruitmentRoutes.OnboardingPlans)]
    public async Task<IActionResult> OnboardingPlans([FromQuery] OnboardingFilterDto filter) => Result(await _onboarding.GetPlans(Me, filter));

    [HttpGet(APIRoutes.RecruitmentRoutes.OnboardingPlan)]
    public async Task<IActionResult> OnboardingPlan(int id) => Result(await _onboarding.GetPlan(Me, id));

    [HttpGet(APIRoutes.RecruitmentRoutes.MyOnboardingTasks)]
    public async Task<IActionResult> MyOnboardingTasks([FromQuery] string? filter) => Result(await _onboarding.MyTasks(Me, filter));

    [HttpPost(APIRoutes.RecruitmentRoutes.UpdateOnboardingTask)]
    public async Task<IActionResult> UpdateOnboardingTask(int id, [FromBody] UpdateTaskDto model) => Result(await _onboarding.UpdateTask(Me, id, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.ReassignOnboardingTask)]
    public async Task<IActionResult> ReassignOnboardingTask(int id, int assigneeId) => Result(await _onboarding.ReassignTask(Me, id, assigneeId));

    [HttpPost(APIRoutes.RecruitmentRoutes.AddOnboardingTask)]
    public async Task<IActionResult> AddOnboardingTask([FromBody] AddTaskDto model) => Result(await _onboarding.AddTask(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.ConfirmJoining)]
    public async Task<IActionResult> ConfirmJoining(int id, [FromBody] ConfirmJoiningDto model) => Result(await _onboarding.ConfirmJoining(Me, id, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.ManagerConfirm)]
    public async Task<IActionResult> ManagerConfirm(int id) => Result(await _onboarding.ManagerConfirm(Me, id));

    [HttpPost(APIRoutes.RecruitmentRoutes.CancelOnboarding)]
    public async Task<IActionResult> CancelOnboarding(int id, [FromBody] RecReasonDto model) => Result(await _onboarding.CancelPlan(Me, id, model?.Reason));

    // ------------------------------------------------------------------ talent pool
    [HttpGet(APIRoutes.RecruitmentRoutes.TalentSearch)]
    public async Task<IActionResult> TalentSearch([FromQuery] TalentFilterDto filter) => Result(await _talent.Search(Me, filter));

    [HttpGet(APIRoutes.RecruitmentRoutes.TalentTags)]
    public async Task<IActionResult> TalentTags() => Result(await _talent.Tags(Me));

    [HttpGet(APIRoutes.RecruitmentRoutes.TalentProfile)]
    public async Task<IActionResult> TalentProfile(int candidateId) => Result(await _talent.Profile(Me, candidateId));

    [HttpPost(APIRoutes.RecruitmentRoutes.TalentSetTags)]
    public async Task<IActionResult> TalentSetTags(int candidateId, [FromBody] SetTagsDto model) => Result(await _talent.SetTags(Me, candidateId, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.TalentAddContact)]
    public async Task<IActionResult> TalentAddContact(int candidateId, [FromBody] ContactLogDto model) => Result(await _talent.AddContact(Me, candidateId, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.TalentAnonymize)]
    public async Task<IActionResult> TalentAnonymize(int candidateId, [FromBody] RecReasonDto model) => Result(await _talent.Anonymize(Me, candidateId, model?.Reason));

    // ------------------------------------------------------------------ message templates
    [HttpGet(APIRoutes.RecruitmentRoutes.MessageTemplates)]
    public async Task<IActionResult> MessageTemplates() => Result(await _messages.GetAll());

    [HttpPost(APIRoutes.RecruitmentRoutes.SaveMessageTemplate)]
    public async Task<IActionResult> SaveMessageTemplate([FromBody] MessageTemplateDto model) => Result(await _messages.Save(Me, model));

    [HttpPost(APIRoutes.RecruitmentRoutes.ResetMessageTemplate)]
    public async Task<IActionResult> ResetMessageTemplate(string key) => Result(await _messages.Reset(Me, key));

    [HttpPost(APIRoutes.RecruitmentRoutes.PreviewMessageTemplate)]
    public IActionResult PreviewMessageTemplate([FromBody] MessageTemplateDto model) => Result(_messages.Preview(model));

    

    private IActionResult Result(ResponseDTO response)
        => response.IsSuccess ? Ok(response) : BadRequest(response);
}
