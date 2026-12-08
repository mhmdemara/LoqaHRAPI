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

/// <summary>Pipeline rules of an application (BR-07).</summary>
public static class ApplicationStages
{
    /// <summary>Stages a recruiter moves candidates through by hand.</summary>
    public static readonly ApplicationStage[] Pipeline =
    {
        ApplicationStage.New, ApplicationStage.CvScreening, ApplicationStage.UnderReview, ApplicationStage.Shortlisted,
        ApplicationStage.HrInterview, ApplicationStage.TechnicalInterview, ApplicationStage.Assessment,
        ApplicationStage.FinalInterview, ApplicationStage.Selected
    };

    /// <summary>Set only by the offer / hiring steps (batches 2 and 3), never by hand.</summary>
    public static readonly ApplicationStage[] SystemOnly =
    {
        ApplicationStage.OfferPreparation, ApplicationStage.OfferSent, ApplicationStage.OfferAccepted, ApplicationStage.Hired
    };

    public static bool IsClosed(ApplicationStage s) => s is ApplicationStage.Hired or ApplicationStage.Rejected or ApplicationStage.Withdrawn;

    public static bool NeedsReason(ApplicationStage s) => s is ApplicationStage.Rejected or ApplicationStage.Withdrawn or ApplicationStage.OnHold;

    public static List<ApplicationStage> Allowed(JobApplicationModel a)
    {
        var s = a.Stage;
        if (IsClosed(s)) return new List<ApplicationStage>();
        var list = new List<ApplicationStage>();
        if (s == ApplicationStage.OnHold)
        {
            if (a.PreviousStage.HasValue && !IsClosed(a.PreviousStage.Value)) list.Add(a.PreviousStage.Value);
            list.AddRange(Pipeline.Where(p => !list.Contains(p)));
        }
        else if (Pipeline.Contains(s))
        {
            list.AddRange(Pipeline.Where(p => p != s));
            list.Add(ApplicationStage.OnHold);
        }
        else
        {
            // offer stages: only hold / reject / withdraw by hand
            list.Add(ApplicationStage.OnHold);
        }
        list.Add(ApplicationStage.Rejected);
        list.Add(ApplicationStage.Withdrawn);
        return list;
    }

    /// <summary>What the candidate sees on the portal (no internal stage names).</summary>
    public static string PublicStatus(ApplicationStage s) => s switch
    {
        ApplicationStage.New => "Submitted",
        ApplicationStage.HrInterview or ApplicationStage.TechnicalInterview or ApplicationStage.Assessment or ApplicationStage.FinalInterview => "Interview",
        ApplicationStage.OfferSent or ApplicationStage.OfferAccepted => "Offer",
        ApplicationStage.Hired => "Hired",
        ApplicationStage.Rejected => "NotSelected",
        ApplicationStage.Withdrawn => "Withdrawn",
        _ => "InReview"   // screening, shortlisted, selected, offer preparation, on hold
    };

    public static bool CandidateCanWithdraw(ApplicationStage s) => !IsClosed(s) && s != ApplicationStage.OfferAccepted;

    /// <summary>
    /// BR-05 / BR-06: one application per candidate and opening. A withdrawn application is reactivated
    /// when the candidate applies again; any other existing application is refused.
    /// The caller saves the DbContext.
    /// </summary>
    public static async Task<(JobApplicationModel? App, bool Reactivated, string? Error)> CreateOrReactivateAsync(
        AppDbContext db, RecruitmentCore core, CandidateModel candidate, JobOpeningModel opening, CandidateSource source,
        string? campaign, int? referredBy, string? coverLetter, int? userId, int? candidateActor, bool ignoreFilters)
    {
        var q = ignoreFilters ? db.JobApplications.IgnoreQueryFilters() : db.JobApplications.AsQueryable();
        var existing = await q.FirstOrDefaultAsync(a => a.JobOpeningId == opening.Id && a.CandidateId == candidate.Id);
        var now = DateTime.UtcNow;
        if (existing != null)
        {
            if (existing.Stage != ApplicationStage.Withdrawn)
                return (null, false, "The candidate already applied to this job");
            existing.Stage = ApplicationStage.New;
            existing.PreviousStage = null;
            existing.StageChangedAt = now;
            existing.AppliedAt = now;
            existing.WithdrawnAt = null;
            existing.LastStageReason = null;
            existing.CoverLetter = RecruitmentCore.Trim(coverLetter, 3000) ?? existing.CoverLetter;
            existing.ExpectedSalary = candidate.ExpectedSalary;
            existing.UpdatedAt = now;
            core.Audit(RecruitmentEntity.Application, existing.Id, "Reapplied", userId, "Withdrawn", "New", candidateId: candidateActor, tenantId: opening.TenantId);
            return (existing, true, null);
        }

        var app = new JobApplicationModel
        {
            ApplicationNumber = await core.NextNumberAsync("APP", opening.TenantId),
            CandidateId = candidate.Id,
            Candidate = candidate,
            JobOpeningId = opening.Id,
            Stage = ApplicationStage.New,
            StageChangedAt = now,
            AppliedAt = now,
            Source = source,
            CampaignCode = RecruitmentCore.Trim(campaign, 100),
            ReferredByUserId = referredBy,
            CoverLetter = RecruitmentCore.Trim(coverLetter, 3000),
            ExpectedSalary = candidate.ExpectedSalary,
            TenantId = opening.TenantId,
            CreatedBy = userId,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.JobApplications.Add(app);
        core.AuditLater(RecruitmentEntity.Application, () => app.Id, "Applied", userId, "New", candidateId: candidateActor, tenantId: opening.TenantId);
        return (app, false, null);
    }
}

public interface IApplicationRepo
{
    Task<ResponseDTO> GetList(int userId, ApplicationFilterDto filter);
    Task<ResponseDTO> StageCounts(int userId, int jobOpeningId);
    Task<ResponseDTO> Get(int userId, int id);
    Task<ResponseDTO> ChangeStage(int userId, ChangeStageDto model);
    Task<ResponseDTO> AddNote(int userId, int applicationId, AddNoteDto model);
}

/// <summary>Applications pipeline (ATS) for the recruitment team; hiring managers read and add notes.</summary>
public class ApplicationRepo : IApplicationRepo
{
    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;
    private readonly ICandidateRepo _candidates;

    private readonly RecruitmentMessaging? _msg;

    public ApplicationRepo(RecruitmentCore core, ICandidateRepo candidates, RecruitmentMessaging? msg = null)
    {
        _core = core;
        _db = core.Db;
        _candidates = candidates;
        _msg = msg;
    }

    public async Task<ResponseDTO> GetList(int userId, ApplicationFilterDto f)
    {
        var scope = await _core.ScopeAsync(userId);
        var q = _core.VisibleApplications(scope).Include(a => a.Candidate).Include(a => a.JobOpening).AsQueryable();
        if (f.JobOpeningId.HasValue) q = q.Where(a => a.JobOpeningId == f.JobOpeningId.Value);
        if (f.Stage.HasValue) q = q.Where(a => a.Stage == f.Stage.Value);
        if (f.Source.HasValue) q = q.Where(a => a.Source == f.Source.Value);
        if (f.ActiveOnly) q = q.Where(a => a.Stage != ApplicationStage.Rejected && a.Stage != ApplicationStage.Withdrawn);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            var sl = s.ToLowerInvariant();
            q = q.Where(a => a.ApplicationNumber.Contains(s) || a.Candidate!.FullName.Contains(s) || a.Candidate.Email.Contains(sl)
                             || (a.Candidate.Mobile != null && a.Candidate.Mobile.Contains(s)));
        }

        q = (f.SortBy ?? "").ToLowerInvariant() switch
        {
            "name" => f.SortDesc ? q.OrderByDescending(a => a.Candidate!.FullName) : q.OrderBy(a => a.Candidate!.FullName),
            "experience" => f.SortDesc ? q.OrderByDescending(a => a.Candidate!.TotalExperienceYears) : q.OrderBy(a => a.Candidate!.TotalExperienceYears),
            "stage" => f.SortDesc ? q.OrderByDescending(a => a.Stage) : q.OrderBy(a => a.Stage),
            "stagechangedat" => f.SortDesc ? q.OrderByDescending(a => a.StageChangedAt) : q.OrderBy(a => a.StageChangedAt),
            _ => f.SortDesc ? q.OrderByDescending(a => a.AppliedAt).ThenByDescending(a => a.Id) : q.OrderBy(a => a.AppliedAt).ThenBy(a => a.Id)
        };

        int total = await q.CountAsync();
        int size = Math.Clamp(f.PageSize, 1, 200);
        int page = Math.Max(f.PageIndex, 1);
        var rows = await q.Skip((page - 1) * size).Take(size).ToListAsync();
        return ResponseDTO.SuccessPaginatedRes(rows.Select(ToListDto).ToList(), total, page, size);
    }

    public async Task<ResponseDTO> StageCounts(int userId, int jobOpeningId)
    {
        var scope = await _core.ScopeAsync(userId);
        var stages = await _core.VisibleApplications(scope).Where(a => a.JobOpeningId == jobOpeningId).Select(a => a.Stage).ToListAsync();
        var result = Enum.GetValues<ApplicationStage>().ToDictionary(s => s.ToString(), s => stages.Count(x => x == s));
        return ResponseDTO.Succeeded("Done", result);
    }

    public async Task<ResponseDTO> Get(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        var a = await _core.VisibleApplications(scope).Include(x => x.Candidate).Include(x => x.JobOpening).Include(x => x.Notes)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (a == null) return ResponseDTO.Error("Application not found");

        bool canManage = RecruitmentCore.CanManageOpening(scope, a.JobOpening!);
        var notes = a.Notes.Where(n => scope.IsTeam || n.Visibility == ApplicationNoteVisibility.HiringTeam).OrderByDescending(n => n.CreatedAt).ToList();
        var names = await _core.UserNamesAsync(notes.Select(n => n.CreatedBy).Append(a.ReferredByUserId));

        var dto = new ApplicationDto();
        Fill(dto, a);
        dto.CoverLetter = a.CoverLetter;
        dto.CampaignCode = a.CampaignCode;
        dto.ReferredByName = RecruitmentCore.Name(names, a.ReferredByUserId);
        dto.LastStageReason = a.LastStageReason;
        dto.PreviousStage = a.PreviousStage;
        dto.CanManage = canManage;
        dto.AllowedStages = canManage ? ApplicationStages.Allowed(a) : new List<ApplicationStage>();
        dto.Notes = notes.Select(n => new ApplicationNoteDto { Id = n.Id, Text = n.Text, Visibility = n.Visibility, ByName = RecruitmentCore.Name(names, n.CreatedBy), At = n.CreatedAt }).ToList();
        dto.History = await _core.HistoryAsync(RecruitmentEntity.Application, a.Id);
        dto.Candidate = await _candidates.BuildDtoAsync(a.Candidate!, scope, includeApplications: scope.IsTeam);
        dto.ScreeningScore = await _db.ApplicationScreenings.Where(s => s.ApplicationId == a.Id).Select(s => (decimal?)s.TotalScore).FirstOrDefaultAsync();
        var rec = await _db.HiringRecommendations.Where(r => r.ApplicationId == a.Id && r.Status != HiringRecommendationStatus.Cancelled)
            .OrderByDescending(r => r.Id).Select(r => new { r.Id, r.Status }).FirstOrDefaultAsync();
        dto.RecommendationId = rec?.Id;
        dto.RecommendationStatus = rec?.Status;
        var offer = await _db.JobOffers.Where(o => o.ApplicationId == a.Id).OrderByDescending(o => o.Id).Select(o => new { o.Id, o.Status }).FirstOrDefaultAsync();
        dto.OfferId = offer?.Id;
        dto.OfferStatus = offer?.Status;
        dto.IsPanelOnly = !scope.IsTeam && a.JobOpening!.HiringManagerId != userId;
        if (dto.IsPanelOnly && dto.Candidate != null)
        {
            // interview panel: profile and CV, not the contact data / other applications
            dto.Candidate.Email = "";
            dto.Candidate.Mobile = null;
            dto.CandidateEmail = null;
            dto.CandidateMobile = null;
            dto.Candidate.DateOfBirth = null;
            dto.Candidate.Applications.Clear();
        }
        return ResponseDTO.Succeeded("Done", dto);
    }

    public async Task<ResponseDTO> ChangeStage(int userId, ChangeStageDto m)
    {
        if (m.ApplicationIds == null || m.ApplicationIds.Count == 0) return ResponseDTO.Error("Select at least one application");
        if (m.ApplicationIds.Count > 200) return ResponseDTO.Error("Too many applications in one action (max 200)");
        if (ApplicationStages.SystemOnly.Contains(m.Stage))
            return ResponseDTO.Error("This stage is set by the offer / hiring process");
        if (ApplicationStages.NeedsReason(m.Stage) && string.IsNullOrWhiteSpace(m.Reason))
            return ResponseDTO.Error("A reason is required for this stage");

        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team can move candidates");

        var ids = m.ApplicationIds.Distinct().ToList();
        var apps = await _core.VisibleApplications(scope).Include(a => a.JobOpening).Include(a => a.Candidate)
            .Where(a => ids.Contains(a.Id)).ToListAsync();
        var result = new BulkResultDto();
        foreach (var id in ids.Where(i => apps.All(a => a.Id != i)))
            result.Errors.Add($"#{id}: not found");

        // batch 2: an application with a live offer is moved through the offer (withdraw it first)
        var withOffer = (await _db.JobOffers.Where(o => ids.Contains(o.ApplicationId) && OfferRepo.ActiveStatuses.Contains(o.Status))
            .Select(o => o.ApplicationId).ToListAsync()).ToHashSet();
        foreach (var a in apps)
        {
            string label = $"{a.ApplicationNumber} ({a.Candidate?.FullName})";
            if (!RecruitmentCore.CanManageOpening(scope, a.JobOpening!)) { result.Errors.Add($"{label}: not your job opening"); continue; }
            if (a.Stage == m.Stage) { result.Errors.Add($"{label}: already in this stage"); continue; }
            if (!ApplicationStages.Allowed(a).Contains(m.Stage)) { result.Errors.Add($"{label}: can not move from {a.Stage} to {m.Stage}"); continue; }
            if (withOffer.Contains(a.Id)) { result.Errors.Add($"{label}: an offer is in progress, withdraw the offer first"); continue; }
            _core.SetStage(a, m.Stage, userId, m.Reason);
            result.Succeeded++;
        }
        if (result.Succeeded > 0) await _db.SaveChangesAsync();
        // batch 3: generic rejection e-mail (the internal reason is never sent)
        if (m.Stage == ApplicationStage.Rejected && m.NotifyCandidate && _msg != null)
            foreach (var a in apps.Where(x => x.Stage == ApplicationStage.Rejected && x.StageChangedAt > DateTime.UtcNow.AddMinutes(-1)))
                if (await _msg.CandidateRejectedAsync(_db, a)) _core.Audit(RecruitmentEntity.Application, a.Id, "RejectionEmailSent", userId);
        if (m.Stage == ApplicationStage.Rejected && m.NotifyCandidate) await _db.SaveChangesAsync();
        return result.Succeeded > 0
            ? ResponseDTO.Succeeded($"{result.Succeeded} application(s) moved", result)
            : ResponseDTO.ErrorData("No application was moved", result);
    }

    public async Task<ResponseDTO> AddNote(int userId, int applicationId, AddNoteDto m)
    {
        if (string.IsNullOrWhiteSpace(m.Text)) return ResponseDTO.Error("The note is empty");
        var scope = await _core.ScopeAsync(userId);
        var a = await _core.VisibleApplications(scope).Include(x => x.JobOpening).FirstOrDefaultAsync(x => x.Id == applicationId);
        if (a == null) return ResponseDTO.Error("Application not found");

        var note = new JobApplicationNoteModel
        {
            ApplicationId = a.Id,
            Text = RecruitmentCore.Trim(m.Text, 3000)!,
            // a hiring manager writes notes the hiring team can see
            Visibility = scope.IsTeam ? m.Visibility : ApplicationNoteVisibility.HiringTeam,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        _db.JobApplicationNotes.Add(note);
        await _db.SaveChangesAsync();

        // the other side is told that a note was added (not its text)
        if (!scope.IsTeam && a.JobOpening?.RecruiterId != null)
            await _core.NotifyAsync(a.JobOpening.RecruiterId, $"New note from the hiring manager on application {a.ApplicationNumber}");
        return ResponseDTO.Succeeded("Note added", note.Id);
    }

    public static ApplicationListDto ToListDto(JobApplicationModel a)
    {
        var d = new ApplicationListDto();
        Fill(d, a);
        return d;
    }

    private static void Fill(ApplicationListDto d, JobApplicationModel a)
    {
        d.Id = a.Id;
        d.ApplicationNumber = a.ApplicationNumber;
        d.CandidateId = a.CandidateId;
        d.CandidateName = a.Candidate?.FullName ?? "";
        d.CandidateEmail = a.Candidate?.Email;
        d.CandidateMobile = a.Candidate?.Mobile;
        d.CurrentJobTitle = a.Candidate?.CurrentJobTitle;
        d.TotalExperienceYears = a.Candidate?.TotalExperienceYears;
        d.JobOpeningId = a.JobOpeningId;
        d.JobReference = a.JobOpening?.ReferenceNumber ?? "";
        d.JobTitle = a.JobOpening?.Title ?? "";
        d.Stage = a.Stage;
        d.Source = a.Source;
        d.AppliedAt = a.AppliedAt;
        d.StageChangedAt = a.StageChangedAt;
        d.ExpectedSalary = a.ExpectedSalary;
    }
}
