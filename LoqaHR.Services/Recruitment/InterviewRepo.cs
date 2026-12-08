using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

public interface IInterviewRepo
{
    Task<ResponseDTO> ForApplication(int userId, int applicationId);
    Task<ResponseDTO> Get(int userId, int id);
    Task<ResponseDTO> MyInterviews(int userId, string? filter);
    Task<ResponseDTO> Schedule(int userId, ScheduleInterviewDto model);
    Task<ResponseDTO> ChangeStatus(int userId, int id, InterviewStatusDto model);
    Task<ResponseDTO> RemindEvaluators(int userId, int id);

    Task<ResponseDTO> GetEvaluationForm(int userId, int interviewId, int? evaluatorId);
    Task<ResponseDTO> SaveEvaluation(int userId, SaveInterviewEvaluationDto model);

    /// <summary>Public calendar file (signed link). Null when the link is not valid.</summary>
    Task<(string FileName, string Content)?> CalendarFile(int id, string? signature);
}

/// <summary>
/// Interviews (section 10): scheduling with a panel, invitations (e-mail + calendar), reschedule / cancel /
/// no-show with reason, independent evaluation of each member (BR-08).
/// </summary>
public class InterviewRepo : IInterviewRepo
{
    private static readonly InterviewStatus[] Closed = { InterviewStatus.Cancelled, InterviewStatus.NoShow };

    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;
    private readonly RecruitmentMessaging _msg;

    public InterviewRepo(RecruitmentCore core, RecruitmentMessaging msg)
    {
        _core = core;
        _db = core.Db;
        _msg = msg;
    }

    // ------------------------------------------------------------------ queries

    public async Task<ResponseDTO> ForApplication(int userId, int applicationId)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!await _core.VisibleApplications(scope).AnyAsync(a => a.Id == applicationId)) return ResponseDTO.Error("Application not found");
        var list = await _db.Interviews.Include(i => i.Panel).Include(i => i.Evaluations).Include(i => i.Application).ThenInclude(a => a!.JobOpening)
            .Where(i => i.ApplicationId == applicationId).OrderBy(i => i.ScheduledAt).ToListAsync();
        // full details (panel + evaluations by the independence rule) for the application tab
        var result = new List<InterviewDto>();
        foreach (var i in list) result.Add(await ToDto(i, scope));
        return ResponseDTO.Succeeded("Done", result);
    }

    public async Task<ResponseDTO> MyInterviews(int userId, string? filter)
    {
        var q = _db.Interviews.Include(i => i.Panel).Include(i => i.Evaluations).Include(i => i.Application)
            .Where(i => i.Panel.Any(p => p.UserId == userId));
        var now = DateTime.UtcNow;
        q = (filter ?? "").ToLowerInvariant() switch
        {
            "upcoming" => q.Where(i => i.Status == InterviewStatus.Scheduled && i.ScheduledAt >= now.AddHours(-2)),
            "toevaluate" => q.Where(i => (i.Status == InterviewStatus.Completed || (i.Status == InterviewStatus.Scheduled && i.ScheduledAt <= now))
                                         && !i.Evaluations.Any(e => e.EvaluatorId == userId && e.Status == EvaluationStatus.Submitted)
                                         && i.Panel.Any(p => p.UserId == userId && p.EvaluationRequired)),
            _ => q
        };
        var list = await q.OrderByDescending(i => i.ScheduledAt).Take(200).ToListAsync();
        if ((filter ?? "").ToLowerInvariant() == "upcoming") list = list.OrderBy(i => i.ScheduledAt).ToList();
        return ResponseDTO.Succeeded("Done", await ToList(list, userId));
    }

    public async Task<ResponseDTO> Get(int userId, int id)
    {
        var i = await Load(id);
        if (i == null) return ResponseDTO.Error("Interview not found");
        var scope = await _core.ScopeAsync(userId);
        if (!await CanSee(scope, i)) return ResponseDTO.Error("Interview not found");
        return ResponseDTO.Succeeded("Done", await ToDto(i, scope));
    }

    private Task<InterviewModel?> Load(int id) =>
        _db.Interviews.Include(i => i.Panel).Include(i => i.Evaluations).Include(i => i.Application).ThenInclude(a => a!.JobOpening)
            .FirstOrDefaultAsync(i => i.Id == id);

    private async Task<bool> CanSee(RecruitmentScope scope, InterviewModel i) =>
        i.Panel.Any(p => p.UserId == scope.UserId) || await _core.VisibleApplications(scope).AnyAsync(a => a.Id == i.ApplicationId);

    private async Task<List<InterviewListDto>> ToList(List<InterviewModel> list, int userId)
    {
        var appIds = list.Select(i => i.ApplicationId).Distinct().ToList();
        var cands = await _db.JobApplications.Where(a => appIds.Contains(a.Id)).Select(a => new { a.Id, a.ApplicationNumber, a.Candidate!.FullName, a.JobOpening!.Title }).ToListAsync();
        return list.Select(i =>
        {
            var d = new InterviewListDto();
            FillList(d, i, userId);
            var c = cands.FirstOrDefault(x => x.Id == i.ApplicationId);
            d.ApplicationNumber = c?.ApplicationNumber;
            d.CandidateName = c?.FullName;
            d.JobTitle = c?.Title;
            return d;
        }).ToList();
    }

    private static void FillList(InterviewListDto d, InterviewModel i, int userId)
    {
        d.Id = i.Id;
        d.ApplicationId = i.ApplicationId;
        d.JobOpeningId = i.JobOpeningId;
        d.Round = i.Round;
        d.Type = i.Type;
        d.Mode = i.Mode;
        d.Status = i.Status;
        d.ScheduledAt = DateTime.SpecifyKind(i.ScheduledAt, DateTimeKind.Utc);
        d.DurationMinutes = i.DurationMinutes;
        d.Location = i.Location;
        d.MeetingUrl = i.MeetingUrl;
        d.PanelCount = i.Panel.Count;
        var submitted = i.Evaluations.Where(e => e.Status == EvaluationStatus.Submitted).ToList();
        d.SubmittedEvaluations = submitted.Count;
        d.RequiredEvaluations = i.Panel.Count(p => p.EvaluationRequired);
        d.AverageScore = submitted.Any(e => e.AverageScore.HasValue) ? Math.Round(submitted.Where(e => e.AverageScore.HasValue).Average(e => e.AverageScore!.Value), 2) : null;
        d.MyRole = i.Panel.FirstOrDefault(p => p.UserId == userId)?.Role;
        d.MyEvaluationStatus = i.Evaluations.FirstOrDefault(e => e.EvaluatorId == userId)?.Status;
    }

    private async Task<InterviewDto> ToDto(InterviewModel i, RecruitmentScope scope)
    {
        var d = new InterviewDto();
        FillList(d, i, scope.UserId);
        var app = i.Application!;
        var cand = await _db.Candidates.Where(c => c.Id == app.CandidateId).Select(c => c.FullName).FirstOrDefaultAsync();
        d.ApplicationNumber = app.ApplicationNumber;
        d.CandidateName = cand;
        d.JobTitle = app.JobOpening?.Title;
        d.CandidateNotes = i.CandidateNotes;
        d.StatusReason = i.StatusReason;
        d.RescheduleCount = i.RescheduleCount;
        d.IcsUrl = _msg.IcsUrl(i) ?? _msg.IcsPath(i);

        var users = await _db.Users.Where(u => i.Panel.Select(p => p.UserId).Contains(u.Id) || i.Evaluations.Select(e => e.EvaluatorId).Contains(u.Id))
            .Select(u => new { u.Id, u.FirstName, u.LastName, u.JobName }).ToListAsync();
        string? name(int id) { var u = users.FirstOrDefault(x => x.Id == id); return u == null ? null : (!string.IsNullOrWhiteSpace(u.LastName) ? u.LastName : u.FirstName); }
        d.Panel = i.Panel.OrderBy(p => p.Role).Select(p => new PanelMemberDto
        { UserId = p.UserId, Name = name(p.UserId), JobName = users.FirstOrDefault(u => u.Id == p.UserId)?.JobName, Role = p.Role, EvaluationRequired = p.EvaluationRequired }).ToList();

        d.CanManage = scope.IsTeam && app.JobOpening != null && RecruitmentCore.CanManageOpening(scope, app.JobOpening);
        bool seeAll = scope.IsTeam || app.JobOpening?.HiringManagerId == scope.UserId;
        // independence: a panel member sees only his own evaluation; the team / hiring manager see the submitted ones
        d.Evaluations = i.Evaluations
            .Where(e => e.EvaluatorId == scope.UserId || (seeAll && e.Status == EvaluationStatus.Submitted))
            .Select(e => ToDto(e, name(e.EvaluatorId))).ToList();
        d.CanEvaluate = i.Panel.Any(p => p.UserId == scope.UserId && p.EvaluationRequired) && CanEvaluateNow(i)
                        && !i.Evaluations.Any(e => e.EvaluatorId == scope.UserId && e.Status == EvaluationStatus.Submitted);
        return d;
    }

    private static EvaluationDto ToDto(InterviewEvaluationModel e, string? name) => new()
    {
        Id = e.Id, InterviewId = e.InterviewId, EvaluatorId = e.EvaluatorId, EvaluatorName = name, Status = e.Status,
        TechnicalKnowledge = e.TechnicalKnowledge, Communication = e.Communication, ProblemSolving = e.ProblemSolving,
        RelevantExperience = e.RelevantExperience, JobFit = e.JobFit, AverageScore = e.AverageScore, Recommendation = e.Recommendation,
        Strengths = e.Strengths, Concerns = e.Concerns, Comments = e.Comments, SubmittedAt = e.SubmittedAt, EditedByAdmin = e.EditedByAdmin
    };

    private static bool CanEvaluateNow(InterviewModel i) =>
        i.Status == InterviewStatus.Completed || (i.Status == InterviewStatus.Scheduled && i.ScheduledAt <= DateTime.UtcNow);

    // ------------------------------------------------------------------ schedule / reschedule

    public async Task<ResponseDTO> Schedule(int userId, ScheduleInterviewDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team can schedule interviews");
        var a = await _core.VisibleApplications(scope).Include(x => x.JobOpening).Include(x => x.Candidate).FirstOrDefaultAsync(x => x.Id == m.ApplicationId);
        if (a == null) return ResponseDTO.Error("Application not found");
        if (!RecruitmentCore.CanManageOpening(scope, a.JobOpening!)) return ResponseDTO.Error("You can not manage this job opening");
        if (ApplicationStages.IsClosed(a.Stage) || a.Stage == ApplicationStage.OnHold) return ResponseDTO.Error($"The application is {a.Stage}: no interview can be scheduled");

        var start = m.ScheduledAt.Kind == DateTimeKind.Local ? m.ScheduledAt.ToUniversalTime() : DateTime.SpecifyKind(m.ScheduledAt, DateTimeKind.Utc);
        var e = new List<string>();
        if (m.Id == 0 && start < DateTime.UtcNow.AddMinutes(-5)) e.Add("The interview date is in the past");
        if (m.DurationMinutes < 10 || m.DurationMinutes > 480) e.Add("Duration must be between 10 and 480 minutes");
        if (m.Mode == InterviewMode.Online && (string.IsNullOrWhiteSpace(m.MeetingUrl) || !Uri.TryCreate(m.MeetingUrl, UriKind.Absolute, out var u) || (u.Scheme != "https" && u.Scheme != "http")))
            e.Add("A valid meeting link is required for an online interview");
        if (m.Mode == InterviewMode.InPerson && string.IsNullOrWhiteSpace(m.Location)) e.Add("The location is required");
        var panelIds = m.Panel.Select(p => p.UserId).Distinct().ToList();
        if (panelIds.Count == 0) e.Add("Add at least one panel member");
        if (panelIds.Count > 10) e.Add("Maximum 10 panel members");
        if (await _db.Users.CountAsync(x => panelIds.Contains(x.Id)) != panelIds.Count) e.Add("A panel member was not found");
        if (m.Id > 0 && string.IsNullOrWhiteSpace(m.Reason)) e.Add("The reason of the reschedule is required");
        if (e.Count > 0) return ResponseDTO.ErrorData("The interview can not be saved", e);

        var now = DateTime.UtcNow;
        InterviewModel? i;
        bool isNew = m.Id == 0;
        if (isNew)
        {
            int round = await _db.Interviews.CountAsync(x => x.ApplicationId == a.Id && x.Status != InterviewStatus.Cancelled) + 1;
            i = new InterviewModel
            {
                ApplicationId = a.Id, JobOpeningId = a.JobOpeningId, CandidateId = a.CandidateId, Round = round, Status = InterviewStatus.Scheduled,
                CalendarUid = Guid.NewGuid().ToString("N") + "@ess-recruitment", TenantId = a.TenantId, CreatedBy = userId, CreatedAt = now
            };
            _db.Interviews.Add(i);
        }
        else
        {
            i = await _db.Interviews.Include(x => x.Panel).Include(x => x.Evaluations).FirstOrDefaultAsync(x => x.Id == m.Id && x.ApplicationId == a.Id);
            if (i == null) return ResponseDTO.Error("Interview not found");
            if (i.Status != InterviewStatus.Scheduled) return ResponseDTO.Error("Only a scheduled interview can be changed");
            if (i.Evaluations.Any(x => x.Status == EvaluationStatus.Submitted)) return ResponseDTO.Error("Evaluations were already submitted for this interview");
            i.RescheduleCount++;
            i.CalendarSequence++;
            i.StatusReason = RecruitmentCore.Trim(m.Reason, 1000);
        }
        var oldStart = i.ScheduledAt;
        i.Type = m.Type;
        i.Mode = m.Mode;
        i.ScheduledAt = start;
        i.DurationMinutes = m.DurationMinutes;
        i.Location = RecruitmentCore.Trim(m.Location, 300);
        i.MeetingUrl = RecruitmentCore.Trim(m.MeetingUrl, 500);
        i.CandidateNotes = RecruitmentCore.Trim(m.CandidateNotes, 1000);
        i.UpdatedBy = userId;
        i.UpdatedAt = now;

        // panel: replace (members that already evaluated stay)
        var oldPanel = i.Panel.Select(p => p.UserId).ToList();
        foreach (var p in i.Panel.Where(p => !panelIds.Contains(p.UserId)).ToList())
        {
            if (i.Evaluations.Any(x => x.EvaluatorId == p.UserId)) continue;
            i.Panel.Remove(p);
            _db.InterviewPanelMembers.Remove(p);
        }
        foreach (var pm in m.Panel.GroupBy(p => p.UserId).Select(g => g.First()))
        {
            var row = i.Panel.FirstOrDefault(p => p.UserId == pm.UserId);
            if (row == null)
            {
                row = new InterviewPanelMemberModel { Interview = i, UserId = pm.UserId, TenantId = i.TenantId, CreatedBy = userId, CreatedAt = now, UpdatedAt = now };
                i.Panel.Add(row);
                if (!isNew) _db.InterviewPanelMembers.Add(row);
            }
            row.Role = pm.Role;
            row.EvaluationRequired = pm.Role != PanelRole.Observer && pm.EvaluationRequired;
        }

        // the application moves to the interview stage (forward only)
        var stage = m.Type switch
        {
            InterviewType.Technical => ApplicationStage.TechnicalInterview,
            InterviewType.Panel or InterviewType.Final => ApplicationStage.FinalInterview,
            _ => ApplicationStage.HrInterview
        };
        _core.AdvanceStage(a, stage, userId, "Interview scheduled");

        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.Interview, i.Id, isNew ? "InterviewScheduled" : "InterviewRescheduled", userId,
            isNew ? null : oldStart.ToString("yyyy-MM-dd HH:mm"), i.ScheduledAt.ToString("yyyy-MM-dd HH:mm"), m.Reason, tenantId: i.TenantId);
        _core.Audit(RecruitmentEntity.Application, a.Id, isNew ? "InterviewScheduled" : "InterviewRescheduled", userId, reason: m.Reason,
            details: $"{i.Type} {i.ScheduledAt:yyyy-MM-dd HH:mm} UTC", tenantId: a.TenantId);
        await _db.SaveChangesAsync();

        await NotifyAsync(i, a, isNew ? "invite" : "reschedule", m.NotifyCandidate, oldPanel);
        return ResponseDTO.Succeeded(isNew ? "Interview scheduled" : "Interview rescheduled", i.Id);
    }

    public async Task<ResponseDTO> ChangeStatus(int userId, int id, InterviewStatusDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        var i = await Load(id);
        if (i == null || !scope.IsTeam || !RecruitmentCore.CanManageOpening(scope, i.Application!.JobOpening!)) return ResponseDTO.Error("Interview not found");
        if (i.Status != InterviewStatus.Scheduled) return ResponseDTO.Error($"The interview is already {i.Status}");
        if (m.Status == InterviewStatus.Scheduled) return ResponseDTO.Error("Use reschedule to change the date");
        if (m.Status != InterviewStatus.Completed && string.IsNullOrWhiteSpace(m.Reason)) return ResponseDTO.Error("A reason is required");
        if (m.Status is InterviewStatus.Completed or InterviewStatus.NoShow && i.ScheduledAt > DateTime.UtcNow)
            return ResponseDTO.Error("The interview has not started yet");

        var from = i.Status;
        i.Status = m.Status;
        i.StatusReason = RecruitmentCore.Trim(m.Reason, 1000);
        if (m.Status == InterviewStatus.Completed) i.CompletedAt = DateTime.UtcNow;
        if (m.Status == InterviewStatus.Cancelled) i.CalendarSequence++;
        i.UpdatedBy = userId;
        i.UpdatedAt = DateTime.UtcNow;
        _core.Audit(RecruitmentEntity.Interview, i.Id, "Interview" + m.Status, userId, from.ToString(), m.Status.ToString(), m.Reason, tenantId: i.TenantId);
        _core.Audit(RecruitmentEntity.Application, i.ApplicationId, "Interview" + m.Status, userId, reason: m.Reason, details: $"{i.Type} #{i.Round}", tenantId: i.TenantId);
        await _db.SaveChangesAsync();

        if (m.Status == InterviewStatus.Cancelled) await NotifyAsync(i, i.Application!, "cancel", true, null);
        if (m.Status == InterviewStatus.Completed) await RemindAsync(i, onlyPending: true);
        return ResponseDTO.Succeeded("Interview " + m.Status);
    }

    public async Task<ResponseDTO> RemindEvaluators(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var i = await Load(id);
        if (i == null || !scope.IsTeam) return ResponseDTO.Error("Interview not found");
        int n = await RemindAsync(i, onlyPending: true);
        _core.Audit(RecruitmentEntity.Interview, i.Id, "EvaluatorsReminded", userId, details: n + " member(s)", tenantId: i.TenantId);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded($"{n} member(s) reminded", n);
    }

    // ------------------------------------------------------------------ evaluations

    public async Task<ResponseDTO> GetEvaluationForm(int userId, int interviewId, int? evaluatorId)
    {
        var scope = await _core.ScopeAsync(userId);
        var i = await Load(interviewId);
        if (i == null || !await CanSee(scope, i)) return ResponseDTO.Error("Interview not found");
        int who = evaluatorId.HasValue && evaluatorId != userId && scope.IsHrAdmin ? evaluatorId.Value : userId;
        if (who == userId && !i.Panel.Any(p => p.UserId == userId) && !scope.IsTeam) return ResponseDTO.Error("You are not in the panel of this interview");

        var e = i.Evaluations.FirstOrDefault(x => x.EvaluatorId == who);
        var names = await _core.UserNamesAsync(new int?[] { who });
        var cand = await _db.Candidates.Include(c => c.Educations).Include(c => c.Experiences).Include(c => c.Skills).FirstOrDefaultAsync(c => c.Id == i.CandidateId);
        var profile = new CandidateProfileDto();
        if (cand != null) CandidateProfile.ToDto(cand, profile);
        profile.Email = "";        // the panel does not need the contact data
        profile.Mobile = null;
        profile.DateOfBirth = null;
        bool member = i.Panel.Any(p => p.UserId == who && p.EvaluationRequired);
        return ResponseDTO.Succeeded("Done", new EvaluationFormDto
        {
            Interview = await ToDto(i, scope),
            Evaluation = e != null ? ToDto(e, RecruitmentCore.Name(names, who)) : new EvaluationDto { InterviewId = i.Id, EvaluatorId = who, EvaluatorName = RecruitmentCore.Name(names, who) },
            Candidate = profile,
            CandidateFiles = await _db.RecruitmentFiles.Where(f => f.Entity == RecruitmentEntity.Candidate && f.EntityId == i.CandidateId && !f.IsDeleted && f.Category == RecruitmentFileCategory.Cv)
                .Select(f => new RecFileDto { Id = f.Id, Category = f.Category, FileName = f.FileName, ContentType = f.ContentType, SizeBytes = f.SizeBytes, UploadedAt = f.CreatedAt }).ToListAsync(),
            ReadOnly = !member || !CanEvaluateNow(i) || (e?.Status == EvaluationStatus.Submitted && !(scope.IsHrAdmin && who != userId))
        });
    }

    public async Task<ResponseDTO> SaveEvaluation(int userId, SaveInterviewEvaluationDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        var i = await Load(m.InterviewId);
        if (i == null || !await CanSee(scope, i)) return ResponseDTO.Error("Interview not found");
        int who = m.EvaluatorId > 0 ? m.EvaluatorId : userId;
        bool asAdmin = who != userId;
        if (asAdmin && !scope.IsHrAdmin) return ResponseDTO.Error("You can not change the evaluation of another member");   // independence
        if (!i.Panel.Any(p => p.UserId == who && p.EvaluationRequired)) return ResponseDTO.Error("Only panel members evaluate the interview");
        if (Closed.Contains(i.Status)) return ResponseDTO.Error($"The interview is {i.Status}");
        if (!CanEvaluateNow(i)) return ResponseDTO.Error("The interview has not started yet");

        var e = i.Evaluations.FirstOrDefault(x => x.EvaluatorId == who);
        if (e?.Status == EvaluationStatus.Submitted && !asAdmin) return ResponseDTO.Error("Your evaluation is already submitted");
        if (asAdmin && e?.Status == EvaluationStatus.Submitted && string.IsNullOrWhiteSpace(m.Reason)) return ResponseDTO.Error("A reason is required to change a submitted evaluation");
        if (asAdmin && e == null) return ResponseDTO.Error("This member has not evaluated yet");

        var scores = new[] { m.TechnicalKnowledge, m.Communication, m.ProblemSolving, m.RelevantExperience, m.JobFit };
        if (scores.Any(s => s.HasValue && (s < 1 || s > 5))) return ResponseDTO.Error("Scores are from 1 to 5");
        bool submit = m.Submit || e?.Status == EvaluationStatus.Submitted;
        if (submit)
        {
            var missing = new List<string>();
            if (scores.Any(s => !s.HasValue)) missing.Add("Give a score to every criterion");
            if (!m.Recommendation.HasValue) missing.Add("Choose a recommendation");
            if (missing.Count > 0) return ResponseDTO.ErrorData("The evaluation is not complete (BR-08)", missing);
        }

        var now = DateTime.UtcNow;
        bool isNew = e == null;
        if (e == null)
        {
            e = new InterviewEvaluationModel { InterviewId = i.Id, EvaluatorId = who, TenantId = i.TenantId, CreatedBy = userId, CreatedAt = now };
            _db.InterviewEvaluations.Add(e);
        }
        var before = e.AverageScore;
        e.TechnicalKnowledge = m.TechnicalKnowledge;
        e.Communication = m.Communication;
        e.ProblemSolving = m.ProblemSolving;
        e.RelevantExperience = m.RelevantExperience;
        e.JobFit = m.JobFit;
        e.AverageScore = scores.All(s => s.HasValue) ? Math.Round((decimal)scores.Sum(s => s!.Value) / scores.Length, 2) : null;
        e.Recommendation = m.Recommendation;
        e.Strengths = RecruitmentCore.Trim(m.Strengths, 2000);
        e.Concerns = RecruitmentCore.Trim(m.Concerns, 2000);
        e.Comments = RecruitmentCore.Trim(m.Comments, 2000);
        e.UpdatedBy = userId;
        e.UpdatedAt = now;
        if (submit && e.Status != EvaluationStatus.Submitted)
        {
            e.Status = EvaluationStatus.Submitted;
            e.SubmittedAt = now;
            _core.Audit(RecruitmentEntity.Interview, i.Id, "EvaluationSubmitted", userId, details: $"{e.AverageScore} {e.Recommendation}", tenantId: i.TenantId);
        }
        else if (asAdmin)
        {
            e.EditedByAdmin = true;
            _core.Audit(RecruitmentEntity.Interview, i.Id, "EvaluationEditedByHr", userId, before?.ToString(), e.AverageScore?.ToString(), m.Reason,
                details: "evaluator " + who, tenantId: i.TenantId);
        }
        // all required evaluations in -> tell the recruiter
        bool allIn = i.Panel.Where(p => p.EvaluationRequired).All(p => p.UserId == who ? e.Status == EvaluationStatus.Submitted
            : i.Evaluations.Any(x => x.EvaluatorId == p.UserId && x.Status == EvaluationStatus.Submitted));
        await _db.SaveChangesAsync();
        if (submit && allIn && !asAdmin)
            await _core.NotifyAsync(i.Application?.JobOpening?.RecruiterId, $"All evaluations are in for interview #{i.Round} ({i.Application?.ApplicationNumber})");
        return ResponseDTO.Succeeded(e.Status == EvaluationStatus.Submitted ? "Evaluation submitted" : "Draft saved", e.Id);
    }

    // ------------------------------------------------------------------ calendar file

    public async Task<(string FileName, string Content)?> CalendarFile(int id, string? signature)
    {
        var i = await _db.Interviews.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
        if (i == null || !_msg.VerifyIcs(i, signature)) return null;
        var title = await Title(i);
        return ($"interview-{i.Id}.ics", RecruitmentMessaging.BuildIcs(i, title.en, i.CandidateNotes, title.company));
    }

    private async Task<(string en, string ar, string company, string code, string job)> Title(InterviewModel i)
    {
        var job = await _db.JobOpenings.IgnoreQueryFilters().Where(o => o.Id == i.JobOpeningId).Select(o => o.Title).FirstOrDefaultAsync() ?? "";
        var t = await _db.Tenants.IgnoreQueryFilters().Where(x => x.Id == i.TenantId).Select(x => new { x.Name, x.NormalizedName }).FirstOrDefaultAsync();
        var (en, ar) = RecruitmentMessaging.TypeName(i.Type);
        return ($"{en} - {job} - {t?.Name}", $"{ar} - {job} - {t?.Name}", t?.Name ?? "", (t?.NormalizedName ?? "").ToLowerInvariant(), job);
    }

    // ------------------------------------------------------------------ notifications

    private async Task NotifyAsync(InterviewModel i, JobApplicationModel a, string kind, bool candidateToo, List<int>? oldPanel)
    {
        var t = await Title(i);
        var (typeEn, typeAr) = RecruitmentMessaging.TypeName(i.Type);
        var (modeEn, modeAr) = RecruitmentMessaging.ModeName(i.Mode);
        string where = i.Mode == InterviewMode.Online ? (i.MeetingUrl ?? "") : (i.Location ?? "");
        string ics = _msg.IcsUrl(i) ?? "";
        string google = RecruitmentMessaging.GoogleCalendarUrl(t.en, i.ScheduledAt, i.DurationMinutes, where, i.CandidateNotes);
        string links(bool ar) => kind == "cancel" ? "" :
            "<p>" + RecruitmentMessaging.Link(ics, ar ? "إضافة إلى التقويم (.ics)" : "Add to calendar (.ics)") + " &nbsp; " +
            RecruitmentMessaging.Link(google, ar ? "تقويم Google" : "Google Calendar") + "</p>";
        string details(bool ar) => RecruitmentMessaging.Rows(
            (ar ? "الوظيفة" : "Job", t.job),
            (ar ? "النوع" : "Type", ar ? typeAr : typeEn),
            (ar ? "الموعد" : "Date & time", _msg.LocalTime(i.ScheduledAt, ar)),
            (ar ? "المدة" : "Duration", ar ? $"{i.DurationMinutes} دقيقة" : $"{i.DurationMinutes} minutes"),
            (ar ? "الطريقة" : "Mode", ar ? modeAr : modeEn),
            (ar ? "المكان / الرابط" : "Location / link", where));

        // candidate
        if (candidateToo)
        {
            var c = await _db.Candidates.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == a.CandidateId);
            if (c != null && !c.IsAnonymized)
            {
                var portal = _msg.PortalUrl(t.code, "applications");
                var key = kind switch { "cancel" => RecruitmentTemplates.InterviewCancelled, "reschedule" => RecruitmentTemplates.InterviewRescheduled, _ => RecruitmentTemplates.InterviewInvitation };
                await _msg.SendEventAsync(_db, i.TenantId, key, c.Email, new MessageValues()
                    .Set("CandidateName", c.FullName).Set("JobTitle", t.job)
                    .Set("Notes", kind == "cancel" ? null : i.CandidateNotes)
                    .Html("DetailsHtml", details(false), details(true))
                    .Html("CalendarLinksHtml", links(false), links(true))
                    .Html("PortalButtonHtml", RecruitmentMessaging.Button(portal, "My applications"), RecruitmentMessaging.Button(portal, "طلباتي")));
            }
        }

        // panel (and removed members on a reschedule)
        var ids = i.Panel.Select(p => p.UserId).Union(oldPanel ?? new List<int>()).Distinct().ToList();
        var users = await _db.Users.Where(u => ids.Contains(u.Id)).Select(u => new { u.Id, u.Email, u.FirstName }).ToListAsync();
        var cand = await _db.Candidates.IgnoreQueryFilters().Where(x => x.Id == a.CandidateId).Select(x => x.FullName).FirstOrDefaultAsync();
        var myInterviews = _msg.AppUrl("recruitment/my-interviews");
        foreach (var u in users)
        {
            bool removed = !i.Panel.Any(p => p.UserId == u.Id);
            string push = removed ? $"You were removed from the interview of {cand}"
                : kind == "cancel" ? $"Interview with {cand} cancelled"
                : kind == "reschedule" ? $"Interview with {cand} moved to {i.ScheduledAt:yyyy-MM-dd HH:mm} UTC"
                : $"You are on the interview panel of {cand} ({t.job})";
            await _core.NotifyAsync(u.Id, push);
            if (removed) continue;
            await _msg.SendAsync(u.Email,
                (kind == "cancel" ? "Cancelled: " : kind == "reschedule" ? "Rescheduled: " : "Interview panel: ") + $"{cand} - {t.job}",
                (kind == "cancel" ? "إلغاء: " : kind == "reschedule" ? "تغيير موعد: " : "لجنة مقابلة: ") + $"{cand} - {t.job}",
                $"<p>{RecruitmentMessaging.H(kind == "cancel" ? "The interview was cancelled." : "You are on the panel of this interview. Please submit your evaluation in \"My interviews\" after the interview.")}</p>" +
                RecruitmentMessaging.Rows(("Candidate", cand)) + details(false) + links(false) + RecruitmentMessaging.Button(myInterviews, "My interviews"),
                $"<p>{RecruitmentMessaging.H(kind == "cancel" ? "تم إلغاء المقابلة." : "أنت عضو في لجنة هذه المقابلة. يرجى تسجيل تقييمك من شاشة \"مقابلاتي\" بعد انتهاء المقابلة.")}</p>" +
                RecruitmentMessaging.Rows(("المرشح", cand)) + details(true) + links(true) + RecruitmentMessaging.Button(myInterviews, "مقابلاتي"));
        }
    }

    private async Task<int> RemindAsync(InterviewModel i, bool onlyPending)
    {
        var pending = i.Panel.Where(p => p.EvaluationRequired && !i.Evaluations.Any(e => e.EvaluatorId == p.UserId && e.Status == EvaluationStatus.Submitted))
            .Select(p => p.UserId).ToList();
        var cand = await _db.Candidates.IgnoreQueryFilters().Where(x => x.Id == i.CandidateId).Select(x => x.FullName).FirstOrDefaultAsync();
        var users = await _db.Users.Where(u => pending.Contains(u.Id)).Select(u => new { u.Id, u.Email }).ToListAsync();
        var url = _msg.AppUrl($"recruitment/interviews/{i.Id}/evaluate");
        foreach (var u in users)
        {
            await _core.NotifyAsync(u.Id, $"Please submit your evaluation of the interview with {cand}");
            await _msg.SendAsync(u.Email, $"Reminder: evaluation of {cand}", $"تذكير: تقييم مقابلة {cand}",
                $"<p>Please submit your evaluation of the interview with <b>{RecruitmentMessaging.H(cand)}</b>.</p>" + RecruitmentMessaging.Button(url, "Evaluate"),
                $"<p>يرجى تسجيل تقييمك لمقابلة <b>{RecruitmentMessaging.H(cand)}</b>.</p>" + RecruitmentMessaging.Button(url, "التقييم"));
        }
        return users.Count;
    }
}
