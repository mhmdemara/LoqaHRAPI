using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

public interface ISelectionRepo
{
    Task<ResponseDTO> Board(int userId, int jobOpeningId);
    Task<ResponseDTO> Get(int userId, int id);
    Task<ResponseDTO> Save(int userId, SaveRecommendationDto model);
    Task<ResponseDTO> Submit(int userId, int id);
    Task<ResponseDTO> Cancel(int userId, int id, string? reason);
}

/// <summary>
/// Final selection (section 11): comparison of the finalists, hiring recommendation (selected + backups)
/// approved through the workflow ("HiringRecommendations"). No offer before the approval (BR-09).
/// </summary>
public class SelectionRepo : ISelectionRepo
{
    public const string WorkflowEntity = "HiringRecommendations";

    private static readonly HiringRecommendationStatus[] Active = { HiringRecommendationStatus.Draft, HiringRecommendationStatus.PendingApproval, HiringRecommendationStatus.Approved };

    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;
    private readonly IWorkflowEngineService _workflow;

    public SelectionRepo(RecruitmentCore core, IWorkflowEngineService workflow)
    {
        _core = core;
        _db = core.Db;
        _workflow = workflow;
    }

    // ------------------------------------------------------------------ board

    public async Task<ResponseDTO> Board(int userId, int jobOpeningId)
    {
        var scope = await _core.ScopeAsync(userId);
        var o = await _core.VisibleOpenings(scope).Include(x => x.Requisition).FirstOrDefaultAsync(x => x.Id == jobOpeningId);
        if (o == null) return ResponseDTO.Error("Job opening not found");

        // finalists: shortlisted and later (rejected / withdrawn excluded)
        var stages = ApplicationStages.Pipeline.SkipWhile(s => s != ApplicationStage.Shortlisted).Concat(ApplicationStages.SystemOnly).ToList();
        var apps = await _db.JobApplications.Include(a => a.Candidate)
            .Where(a => a.JobOpeningId == jobOpeningId && (stages.Contains(a.Stage) || (a.Stage == ApplicationStage.OnHold && a.PreviousStage.HasValue && stages.Contains(a.PreviousStage.Value))))
            .ToListAsync();
        var ids = apps.Select(a => a.Id).ToList();
        var screenings = await _db.ApplicationScreenings.Where(s => ids.Contains(s.ApplicationId)).ToListAsync();
        var interviews = await _db.Interviews.Include(i => i.Evaluations).Where(i => ids.Contains(i.ApplicationId) && i.Status != InterviewStatus.Cancelled).ToListAsync();
        var assessments = await _db.Assessments.Where(x => ids.Contains(x.ApplicationId) && x.Status == AssessmentStatus.Completed).ToListAsync();
        var recs = await _db.HiringRecommendations.Include(r => r.Backups).Where(r => r.JobOpeningId == jobOpeningId).OrderByDescending(r => r.Id).ToListAsync();

        var board = new SelectionBoardDto
        {
            JobOpeningId = o.Id, ReferenceNumber = o.ReferenceNumber, Title = o.Title, Vacancies = o.Vacancies, HiredCount = o.HiredCount,
            SalaryFrom = o.Requisition?.SalaryFrom ?? o.SalaryFrom, SalaryTo = o.Requisition?.SalaryTo ?? o.SalaryTo,
            OpenSlots = await OpenSlotsAsync(o, null),
            CanManage = scope.IsTeam && RecruitmentCore.CanManageOpening(scope, o),
        };
        foreach (var a in apps)
        {
            var evals = interviews.Where(i => i.ApplicationId == a.Id).SelectMany(i => i.Evaluations).Where(e => e.Status == EvaluationStatus.Submitted).ToList();
            var sc = screenings.FirstOrDefault(s => s.ApplicationId == a.Id);
            board.Candidates.Add(new CandidateComparisonDto
            {
                ApplicationId = a.Id, CandidateId = a.CandidateId, CandidateName = a.Candidate?.FullName ?? "", CurrentJobTitle = a.Candidate?.CurrentJobTitle,
                Stage = a.Stage, ScreeningScore = sc?.TotalScore, ScreeningRecommendation = sc?.Recommendation,
                InterviewsDone = interviews.Count(i => i.ApplicationId == a.Id && i.Status == InterviewStatus.Completed),
                InterviewAverage = evals.Any(e => e.AverageScore.HasValue) ? Math.Round(evals.Where(e => e.AverageScore.HasValue).Average(e => e.AverageScore!.Value), 2) : null,
                Recommendations = evals.Where(e => e.Recommendation.HasValue).GroupBy(e => e.Recommendation!.Value.ToString()).ToDictionary(g => g.Key, g => g.Count()),
                AssessmentsPassed = assessments.Count(x => x.ApplicationId == a.Id && x.Result == AssessmentResult.Passed),
                AssessmentsFailed = assessments.Count(x => x.ApplicationId == a.Id && x.Result == AssessmentResult.Failed),
                TotalExperienceYears = a.Candidate?.TotalExperienceYears, ExpectedSalary = a.ExpectedSalary ?? a.Candidate?.ExpectedSalary,
                NoticePeriodDays = a.Candidate?.NoticePeriodDays, AvailabilityDate = a.Candidate?.AvailabilityDate,
                RecommendationStatus = recs.FirstOrDefault(r => r.ApplicationId == a.Id && Active.Contains(r.Status))?.Status
            });
        }
        board.Candidates = board.Candidates
            .OrderByDescending(c => c.InterviewAverage ?? 0).ThenByDescending(c => c.ScreeningScore ?? 0).ToList();
        board.Recommendations = await ToDtos(recs, scope, withSteps: true); // few per opening: show who approved
        return ResponseDTO.Succeeded("Done", board);
    }

    /// <summary>Vacancies - hired - active recommendations (an approved recommendation whose offer was declined frees the slot).</summary>
    private async Task<int> OpenSlotsAsync(JobOpeningModel o, int? excludeId)
    {
        var active = await _db.HiringRecommendations
            .Where(r => r.JobOpeningId == o.Id && (r.Status == HiringRecommendationStatus.PendingApproval || r.Status == HiringRecommendationStatus.Approved)
                        && (!excludeId.HasValue || r.Id != excludeId.Value))
            .Select(r => r.ApplicationId).ToListAsync();
        // still alive = the application is not closed (hired ones are counted in HiredCount)
        int alive = await _db.JobApplications.CountAsync(a => active.Contains(a.Id) && a.Stage != ApplicationStage.Rejected && a.Stage != ApplicationStage.Withdrawn && a.Stage != ApplicationStage.Hired);
        return Math.Max(o.Vacancies - o.HiredCount - alive, 0);
    }

    public async Task<ResponseDTO> Get(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var r = await _db.HiringRecommendations.Include(x => x.Backups).FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return ResponseDTO.Error("Recommendation not found");
        bool visible = await _core.VisibleOpenings(scope).AnyAsync(o => o.Id == r.JobOpeningId) || await IsApproverAsync(userId, id);
        if (!visible) return ResponseDTO.Error("Recommendation not found");
        return ResponseDTO.Succeeded("Done", (await ToDtos(new List<HiringRecommendationModel> { r }, scope, withSteps: true))[0]);
    }

    private Task<bool> IsApproverAsync(int userId, int id) =>
        _db.WorkflowStepInstances.AnyAsync(s => s.WorkflowInstance.TargetEntity == WorkflowEntity && s.WorkflowInstance.TargetEntityId == id
                                                && (s.AssignedToUserId == userId || s.ActionByUserId == userId));

    private async Task<List<HiringRecommendationDto>> ToDtos(List<HiringRecommendationModel> recs, RecruitmentScope scope, bool withSteps)
    {
        var appIds = recs.Select(r => r.ApplicationId).Concat(recs.SelectMany(r => r.Backups.Select(b => b.ApplicationId))).Distinct().ToList();
        var cands = await _db.JobApplications.Where(a => appIds.Contains(a.Id)).Select(a => new { a.Id, a.Candidate!.FullName, a.Stage }).ToListAsync();
        var openingIds = recs.Select(r => r.JobOpeningId).Distinct().ToList();
        var openings = await _db.JobOpenings.Where(o => openingIds.Contains(o.Id)).ToListAsync();
        var recIds = recs.Select(r => r.Id).ToList();
        var offers = await _db.JobOffers.Where(x => recIds.Contains(x.RecommendationId) && x.Status != OfferStatus.Withdrawn && x.Status != OfferStatus.Rejected && x.Status != OfferStatus.Expired)
            .Select(x => new { x.Id, x.RecommendationId }).ToListAsync();
        var names = await _core.UserNamesAsync(recs.Select(r => r.CreatedBy));
        var list = new List<HiringRecommendationDto>();
        foreach (var r in recs)
        {
            var o = openings.FirstOrDefault(x => x.Id == r.JobOpeningId);
            bool manage = o != null && scope.IsTeam && RecruitmentCore.CanManageOpening(scope, o);
            var offerId = offers.FirstOrDefault(x => x.RecommendationId == r.Id)?.Id;
            list.Add(new HiringRecommendationDto
            {
                Id = r.Id, RecommendationNumber = r.RecommendationNumber, JobOpeningId = r.JobOpeningId, JobTitle = o?.Title, ApplicationId = r.ApplicationId,
                CandidateName = cands.FirstOrDefault(c => c.Id == r.ApplicationId)?.FullName, Status = r.Status, Justification = r.Justification,
                HrRecommendation = r.HrRecommendation, HiringManagerRecommendation = r.HiringManagerRecommendation, ProposedSalary = r.ProposedSalary,
                ProposedJoiningDate = r.ProposedJoiningDate, IsAboveRange = r.IsAboveRange, CreatedAt = r.CreatedAt, CreatedByName = RecruitmentCore.Name(names, r.CreatedBy),
                SubmittedAt = r.SubmittedAt, ApprovedAt = r.ApprovedAt,
                Backups = r.Backups.OrderBy(b => b.Rank).Select(b => new BackupCandidateDto { ApplicationId = b.ApplicationId, Rank = b.Rank, CandidateName = cands.FirstOrDefault(c => c.Id == b.ApplicationId)?.FullName }).ToList(),
                WorkflowSteps = withSteps ? await _core.WorkflowStepsAsync(r.WorkflowInstanceId) : new List<WorkflowStepViewDto>(),
                OfferId = offerId,
                CanSubmit = manage && r.Status is HiringRecommendationStatus.Draft or HiringRecommendationStatus.Rejected,
                CanCancel = manage && r.Status is HiringRecommendationStatus.Draft or HiringRecommendationStatus.PendingApproval or HiringRecommendationStatus.Rejected
                            || manage && r.Status == HiringRecommendationStatus.Approved && offerId == null,
                CanCreateOffer = manage && r.Status == HiringRecommendationStatus.Approved && offerId == null
                                 && cands.FirstOrDefault(c => c.Id == r.ApplicationId)?.Stage == ApplicationStage.Selected
            });
        }
        return list;
    }

    // ------------------------------------------------------------------ save / submit / cancel

    public async Task<ResponseDTO> Save(int userId, SaveRecommendationDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team prepares hiring recommendations");
        var a = await _core.VisibleApplications(scope).Include(x => x.JobOpening).ThenInclude(o => o!.Requisition).FirstOrDefaultAsync(x => x.Id == m.ApplicationId);
        if (a == null) return ResponseDTO.Error("Application not found");
        var o = a.JobOpening!;
        if (!RecruitmentCore.CanManageOpening(scope, o)) return ResponseDTO.Error("You can not manage this job opening");

        var e = new List<string>();
        if (ApplicationStages.IsClosed(a.Stage) || a.Stage == ApplicationStage.OnHold) e.Add($"The application is {a.Stage}");
        if (Array.IndexOf(ApplicationStages.Pipeline, a.Stage) < Array.IndexOf(ApplicationStages.Pipeline, ApplicationStage.Shortlisted) && a.Stage != ApplicationStage.Selected)
            e.Add("Only a shortlisted / interviewed candidate can be recommended");
        if (string.IsNullOrWhiteSpace(m.Justification)) e.Add("The justification is required");
        if (m.ProposedSalary is < 0) e.Add("The salary can not be negative");
        if (m.ProposedJoiningDate.HasValue && m.ProposedJoiningDate.Value.Date < DateTime.UtcNow.Date) e.Add("The joining date is in the past");
        var backups = m.BackupApplicationIds.Where(x => x != a.Id).Distinct().ToList();
        if (backups.Count > 0)
        {
            var ok = await _db.JobApplications.CountAsync(x => backups.Contains(x.Id) && x.JobOpeningId == o.Id && x.Stage != ApplicationStage.Rejected && x.Stage != ApplicationStage.Withdrawn);
            if (ok != backups.Count) e.Add("Backups must be active candidates of the same job");
        }
        if (await _db.HiringRecommendations.AnyAsync(r => r.ApplicationId == a.Id && r.Id != m.Id && (r.Status == HiringRecommendationStatus.Draft || r.Status == HiringRecommendationStatus.PendingApproval || r.Status == HiringRecommendationStatus.Approved)))
            e.Add("This candidate already has an active recommendation");
        if (await OpenSlotsAsync(o, m.Id == 0 ? null : m.Id) <= 0) e.Add("All the vacancies of this job already have a selected candidate");
        if (e.Count > 0) return ResponseDTO.ErrorData("The recommendation can not be saved", e);

        HiringRecommendationModel? r;
        var now = DateTime.UtcNow;
        bool isNew = m.Id == 0;
        if (isNew)
        {
            r = new HiringRecommendationModel
            {
                RecommendationNumber = await _core.NextNumberAsync("HRC", a.TenantId), JobOpeningId = o.Id, TenantId = a.TenantId,
                Status = HiringRecommendationStatus.Draft, CreatedBy = userId, CreatedAt = now
            };
            _db.HiringRecommendations.Add(r);
        }
        else
        {
            r = await _db.HiringRecommendations.Include(x => x.Backups).FirstOrDefaultAsync(x => x.Id == m.Id && x.JobOpeningId == o.Id);
            if (r == null) return ResponseDTO.Error("Recommendation not found");
            if (r.Status is not (HiringRecommendationStatus.Draft or HiringRecommendationStatus.Rejected)) return ResponseDTO.Error("Only a draft or rejected recommendation can be changed");
        }
        r.ApplicationId = a.Id;
        r.Justification = RecruitmentCore.Trim(m.Justification, 2000)!;
        r.HrRecommendation = RecruitmentCore.Trim(m.HrRecommendation, 1000);
        r.HiringManagerRecommendation = RecruitmentCore.Trim(m.HiringManagerRecommendation, 1000);
        r.ProposedSalary = m.ProposedSalary;
        r.ProposedJoiningDate = m.ProposedJoiningDate?.Date;
        var max = o.Requisition?.SalaryTo ?? o.SalaryTo;
        r.IsAboveRange = max.HasValue && m.ProposedSalary.HasValue && m.ProposedSalary > max;
        r.UpdatedBy = userId;
        r.UpdatedAt = now;
        foreach (var b in r.Backups.ToList()) { r.Backups.Remove(b); if (b.Id > 0) _db.HiringRecommendationBackups.Remove(b); }
        int rank = 0;
        foreach (var bid in backups)
        {
            var row = new HiringRecommendationBackupModel { Recommendation = r, ApplicationId = bid, Rank = ++rank, TenantId = r.TenantId, CreatedAt = now, UpdatedAt = now };
            r.Backups.Add(row);
            if (!isNew) _db.HiringRecommendationBackups.Add(row);
        }
        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.HiringRecommendation, r.Id, isNew ? "Created" : "Updated", userId, to: r.Status.ToString());
        await _db.SaveChangesAsync();
        if (m.Submit) return await Submit(userId, r.Id);
        return ResponseDTO.Succeeded("Saved", r.Id);
    }

    public async Task<ResponseDTO> Submit(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var r = await _db.HiringRecommendations.FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return ResponseDTO.Error("Recommendation not found");
        var a = await _db.JobApplications.Include(x => x.JobOpening).FirstOrDefaultAsync(x => x.Id == r.ApplicationId);
        if (a == null || !scope.IsTeam || !RecruitmentCore.CanManageOpening(scope, a.JobOpening!)) return ResponseDTO.Error("You can not manage this job opening");
        if (r.Status is not (HiringRecommendationStatus.Draft or HiringRecommendationStatus.Rejected)) return ResponseDTO.Error("Only a draft or rejected recommendation can be sent");
        if (ApplicationStages.IsClosed(a.Stage) || a.Stage == ApplicationStage.OnHold) return ResponseDTO.Error($"The application is {a.Stage}");

        var previous = r.Status;
        r.Status = HiringRecommendationStatus.PendingApproval;
        r.SubmittedAt = DateTime.UtcNow;
        r.UpdatedBy = userId;
        await _db.SaveChangesAsync();
        var res = await _workflow.StartWorkflowAsync(WorkflowEntity, r.Id, userId, a.JobOpening!.HiringManagerId);
        if (!res.IsSuccess)
        {
            r.Status = previous;
            r.SubmittedAt = null;
            await _db.SaveChangesAsync();
            return res;
        }
        if (res.Data is LoqaHR.Dtos.Workflow.WorkflowInstanceDto wi) r.WorkflowInstanceId = wi.Id;
        _core.AdvanceStage(a, ApplicationStage.Selected, userId, "Hiring recommendation " + r.RecommendationNumber);
        _core.Audit(RecruitmentEntity.HiringRecommendation, r.Id, previous == HiringRecommendationStatus.Rejected ? "Resubmitted" : "Submitted", userId, previous.ToString(), r.Status.ToString());
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Sent for approval", new { r.Id, r.Status });
    }

    public async Task<ResponseDTO> Cancel(int userId, int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");
        var scope = await _core.ScopeAsync(userId);
        var r = await _db.HiringRecommendations.FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return ResponseDTO.Error("Recommendation not found");
        var o = await _db.JobOpenings.FirstOrDefaultAsync(x => x.Id == r.JobOpeningId);
        if (o == null || !scope.IsTeam || !RecruitmentCore.CanManageOpening(scope, o)) return ResponseDTO.Error("You can not manage this job opening");
        if (r.Status == HiringRecommendationStatus.Cancelled) return ResponseDTO.Error("Already cancelled");
        if (await _db.JobOffers.AnyAsync(x => x.RecommendationId == id && x.Status != OfferStatus.Withdrawn && x.Status != OfferStatus.Rejected && x.Status != OfferStatus.Expired))
            return ResponseDTO.Error("An offer exists for this recommendation: withdraw it first");
        var from = r.Status;
        if (from == HiringRecommendationStatus.PendingApproval)
        {
            var res = await _workflow.CancelWorkflowAsync(WorkflowEntity, id, userId, reason);
            if (!res.IsSuccess) return res;
        }
        r.Status = HiringRecommendationStatus.Cancelled;
        r.UpdatedBy = userId;
        r.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.HiringRecommendation, id, "Cancelled", userId, from.ToString(), "Cancelled", reason);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Recommendation cancelled");
    }
}
