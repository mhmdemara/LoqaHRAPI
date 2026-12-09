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

public interface ITalentPoolRepo
{
    Task<ResponseDTO> Search(int userId, TalentFilterDto f);
    Task<ResponseDTO> Tags(int userId);
    Task<ResponseDTO> Profile(int userId, int candidateId);
    Task<ResponseDTO> SetTags(int userId, int candidateId, SetTagsDto m);
    Task<ResponseDTO> AddContact(int userId, int candidateId, ContactLogDto m);
    Task<ResponseDTO> Anonymize(int userId, int candidateId, string? reason);
}

/// <summary>
/// Section 16: search the candidates already in the system (no duplicate profile: a new job = a new application
/// of the same candidate), tags, contact history, previous results, and anonymization when the retention period
/// passed or the candidate asks for it. History rows are kept (BR-15), personal data is removed.
/// </summary>
public class TalentPoolRepo : ITalentPoolRepo
{
    private readonly RecruitmentCore _core;
    private readonly IRecruitmentFileService _files;
    private readonly RecruitmentMessaging _msg;
    private AppDbContext _db => _core.Db;

    public TalentPoolRepo(RecruitmentCore core, IRecruitmentFileService files, RecruitmentMessaging msg)
    {
        _core = core;
        _files = files;
        _msg = msg;
    }

    private static readonly string[] ReachedShortlist =
    {
        nameof(ApplicationStage.Shortlisted), nameof(ApplicationStage.HrInterview), nameof(ApplicationStage.TechnicalInterview), nameof(ApplicationStage.Assessment),
        nameof(ApplicationStage.FinalInterview), nameof(ApplicationStage.Selected), nameof(ApplicationStage.OfferPreparation), nameof(ApplicationStage.OfferSent),
        nameof(ApplicationStage.OfferAccepted), nameof(ApplicationStage.Hired)
    };

    public static string NormalizeTag(string? t) => string.Join('-', (t ?? "").Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

    private int? _retentionMonths;
    private DateTime RetentionLimit => DateTime.UtcNow.AddMonths(-Math.Max(1, _retentionMonths ??= _msg.Settings.RetentionMonths));

    private sealed record Stats(int Count, bool Active, string? LastJob, ApplicationStage? LastStage, DateTime? LastActivity, decimal? Screening, decimal? Interview, bool Shortlisted, bool HasHire);

    private async Task<Dictionary<int, Stats>> StatsAsync(List<int> candidateIds)
    {
        var apps = await _db.JobApplications.Where(a => candidateIds.Contains(a.CandidateId))
            .Select(a => new { a.Id, a.CandidateId, a.Stage, a.AppliedAt, a.StageChangedAt, Job = a.JobOpening!.Title }).ToListAsync();
        var appIds = apps.Select(a => a.Id).ToList();
        var screening = await _db.ApplicationScreenings.Where(s => appIds.Contains(s.ApplicationId)).Select(s => new { s.ApplicationId, s.TotalScore }).ToListAsync();
        var evals = await _db.InterviewEvaluations.Where(e => appIds.Contains(e.Interview!.ApplicationId) && e.Status == EvaluationStatus.Submitted && e.AverageScore != null)
            .Select(e => new { e.Interview!.ApplicationId, e.AverageScore }).ToListAsync();
        var reached = await _db.RecruitmentAudit.Where(x => x.Entity == RecruitmentEntity.Application && appIds.Contains(x.EntityId)
                                                       && ((x.ToStatus != null && ReachedShortlist.Contains(x.ToStatus)) || (x.FromStatus != null && ReachedShortlist.Contains(x.FromStatus))))
            .Select(x => x.EntityId).Distinct().ToListAsync();
        var contacts = await _db.CandidateContactLogs.Where(c => candidateIds.Contains(c.CandidateId)).GroupBy(c => c.CandidateId)
            .Select(g => new { g.Key, Last = g.Max(x => x.ContactedAt) }).ToListAsync();
        var result = new Dictionary<int, Stats>();
        foreach (var id in candidateIds)
        {
            var mine = apps.Where(a => a.CandidateId == id).OrderByDescending(a => a.StageChangedAt).ToList();
            var ids = mine.Select(a => a.Id).ToHashSet();
            var last = mine.FirstOrDefault();
            var dates = mine.Select(a => (DateTime?)a.StageChangedAt).Append(contacts.FirstOrDefault(c => c.Key == id)?.Last).Where(d => d.HasValue).ToList();
            var ev = evals.Where(e => ids.Contains(e.ApplicationId)).GroupBy(e => e.ApplicationId).Select(g => g.Average(x => x.AverageScore!.Value)).ToList();
            result[id] = new Stats(mine.Count, mine.Any(a => !ApplicationStages.IsClosed(a.Stage)), last?.Job, last?.Stage, dates.Count > 0 ? dates.Max() : null,
                screening.Where(s => ids.Contains(s.ApplicationId)).Select(s => (decimal?)s.TotalScore).Max(),
                ev.Count > 0 ? Math.Round(ev.Max(), 2) : null,
                mine.Any(a => reached.Contains(a.Id) || ReachedShortlist.Contains(a.Stage.ToString())),
                mine.Any(a => a.Stage == ApplicationStage.Hired));
        }
        return result;
    }

    public async Task<ResponseDTO> Search(int userId, TalentFilterDto f)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team uses the talent pool");
        var q = _db.Candidates.Where(c => !c.IsAnonymized);
        if (!string.IsNullOrWhiteSpace(f.Search))
        {
            var s = f.Search.Trim();
            q = q.Where(c => c.FullName.Contains(s) || c.Email.Contains(s) || (c.CurrentJobTitle != null && c.CurrentJobTitle.Contains(s)) || c.CandidateNumber.Contains(s)
                             || c.Experiences.Any(e => e.Position.Contains(s)) || c.Educations.Any(e => (e.Major != null && e.Major.Contains(s)) || e.Degree.Contains(s)));
        }
        if (!string.IsNullOrWhiteSpace(f.Skill)) { var s = f.Skill.Trim(); q = q.Where(c => c.Skills.Any(k => k.Name.Contains(s))); }
        if (f.MinYears.HasValue) q = q.Where(c => c.TotalExperienceYears >= f.MinYears);
        if (f.MaxYears.HasValue) q = q.Where(c => c.TotalExperienceYears <= f.MaxYears);
        if (!string.IsNullOrWhiteSpace(f.City)) { var s = f.City.Trim(); q = q.Where(c => c.City != null && c.City.Contains(s)); }
        if (f.Source.HasValue) q = q.Where(c => c.Source == f.Source.Value);
        if (!string.IsNullOrWhiteSpace(f.Tag))
        {
            var tag = NormalizeTag(f.Tag);
            var tagged = _db.CandidateTags.Where(t => t.Tag == tag).Select(t => t.CandidateId);
            q = q.Where(c => tagged.Contains(c.Id));
        }
        var rows = await q.Include(c => c.Skills).OrderByDescending(c => c.UpdatedAt).Take(2000).ToListAsync();
        var ids = rows.Select(c => c.Id).ToList();
        var stats = await StatsAsync(ids);
        var tags = await _db.CandidateTags.Where(t => ids.Contains(t.CandidateId)).ToListAsync();
        var limit = RetentionLimit;
        IEnumerable<CandidateModel> list = rows;
        if (f.AvailableOnly) list = list.Where(c => !stats[c.Id].Active && !stats[c.Id].HasHire);
        if (f.PreviouslyShortlisted) list = list.Where(c => stats[c.Id].Shortlisted);
        if (f.RetentionDue) list = list.Where(c => !stats[c.Id].Active && !stats[c.Id].HasHire && (stats[c.Id].LastActivity ?? c.UpdatedAt) < limit);
        var all = list.ToList();
        var page = all.Skip((Math.Max(f.PageIndex, 1) - 1) * f.PageSize).Take(f.PageSize).Select(c =>
        {
            var st = stats[c.Id];
            return new TalentListDto
            {
                Id = c.Id, CandidateNumber = c.CandidateNumber, FullName = c.FullName, CurrentJobTitle = c.CurrentJobTitle, TotalExperienceYears = c.TotalExperienceYears,
                City = c.City, Source = c.Source, Tags = tags.Where(t => t.CandidateId == c.Id).Select(t => t.Tag).OrderBy(t => t).ToList(),
                Skills = c.Skills.Select(k => k.Name).Take(8).ToList(), ApplicationsCount = st.Count, HasActiveApplication = st.Active, LastJobTitle = st.LastJob,
                LastStage = st.LastStage, LastActivityAt = st.LastActivity ?? c.UpdatedAt, BestScreeningScore = st.Screening, BestInterviewAverage = st.Interview
            };
        }).ToList();
        return ResponseDTO.SuccessPaginatedRes(page, all.Count, f.PageIndex, f.PageSize);
    }

    public async Task<ResponseDTO> Tags(int userId)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team uses the talent pool");
        var list = await _db.CandidateTags.GroupBy(t => t.Tag).Select(g => new TagCountDto { Tag = g.Key, Count = g.Count() }).OrderByDescending(t => t.Count).ThenBy(t => t.Tag).ToListAsync();
        return ResponseDTO.Succeeded("Done", list);
    }

    public async Task<ResponseDTO> Profile(int userId, int candidateId)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team uses the talent pool");
        var c = await _db.Candidates.FirstOrDefaultAsync(x => x.Id == candidateId && !x.IsAnonymized);
        if (c == null) return ResponseDTO.Error("Candidate not found");
        var stats = (await StatsAsync(new List<int> { candidateId }))[candidateId];
        var contacts = await _db.CandidateContactLogs.Where(x => x.CandidateId == candidateId).OrderByDescending(x => x.ContactedAt).ToListAsync();
        var names = await _core.UserNamesAsync(contacts.Select(x => x.CreatedBy));
        var jobIds = contacts.Where(x => x.JobOpeningId.HasValue).Select(x => x.JobOpeningId!.Value).ToList();
        var jobs = await _db.JobOpenings.Where(o => jobIds.Contains(o.Id)).Select(o => new { o.Id, o.Title }).ToListAsync();
        var apps = await _db.JobApplications.Where(a => a.CandidateId == candidateId).Include(a => a.JobOpening).OrderByDescending(a => a.AppliedAt).ToListAsync();
        var appIds = apps.Select(a => a.Id).ToList();
        var scr = await _db.ApplicationScreenings.Where(s => appIds.Contains(s.ApplicationId)).ToListAsync();
        var evals = await _db.InterviewEvaluations.Where(e => appIds.Contains(e.Interview!.ApplicationId) && e.Status == EvaluationStatus.Submitted && e.AverageScore != null)
            .Select(e => new { e.Interview!.ApplicationId, e.AverageScore }).ToListAsync();
        return ResponseDTO.Succeeded("Done", new TalentProfileDto
        {
            CandidateId = candidateId,
            Tags = await _db.CandidateTags.Where(t => t.CandidateId == candidateId).OrderBy(t => t.Tag).Select(t => t.Tag).ToListAsync(),
            Contacts = contacts.Select(x => new ContactLogDto
            {
                Id = x.Id, Channel = x.Channel, Note = x.Note, ContactedAt = x.ContactedAt, JobOpeningId = x.JobOpeningId,
                JobTitle = jobs.FirstOrDefault(j => j.Id == x.JobOpeningId)?.Title, ByName = RecruitmentCore.Name(names, x.CreatedBy)
            }).ToList(),
            History = apps.Select(a => new TalentHistoryDto
            {
                ApplicationId = a.Id, JobReference = a.JobOpening?.ReferenceNumber ?? "", JobTitle = a.JobOpening?.Title ?? "", Stage = a.Stage, AppliedAt = a.AppliedAt,
                ScreeningScore = scr.FirstOrDefault(s => s.ApplicationId == a.Id)?.TotalScore,
                InterviewAverage = evals.Where(e => e.ApplicationId == a.Id).Select(e => e.AverageScore).DefaultIfEmpty(null).Average() is decimal avg ? Math.Round(avg, 2) : null,
                LastReason = a.LastStageReason
            }).ToList(),
            LastActivityAt = stats.LastActivity ?? c.UpdatedAt,
            RetentionDue = !stats.Active && !stats.HasHire && (stats.LastActivity ?? c.UpdatedAt) < RetentionLimit,
            CanAnonymize = scope.IsHrAdmin && !stats.Active && !stats.HasHire
        });
    }

    public async Task<ResponseDTO> SetTags(int userId, int candidateId, SetTagsDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team uses the talent pool");
        if (!await _db.Candidates.AnyAsync(c => c.Id == candidateId && !c.IsAnonymized)) return ResponseDTO.Error("Candidate not found");
        var tags = m.Tags.Select(NormalizeTag).Where(t => t.Length > 0).Distinct().ToList();
        if (tags.Count > 20) return ResponseDTO.Error("At most 20 tags");
        if (tags.Any(t => t.Length > 60)) return ResponseDTO.Error("A tag is too long (60 characters)");
        var current = await _db.CandidateTags.Where(t => t.CandidateId == candidateId).ToListAsync();
        _db.CandidateTags.RemoveRange(current.Where(t => !tags.Contains(t.Tag)));
        foreach (var t in tags.Where(t => current.All(c => c.Tag != t)))
            _db.CandidateTags.Add(new CandidateTagModel { CandidateId = candidateId, Tag = t, CreatedBy = userId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", tags);
    }

    public async Task<ResponseDTO> AddContact(int userId, int candidateId, ContactLogDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team uses the talent pool");
        if (!await _db.Candidates.AnyAsync(c => c.Id == candidateId && !c.IsAnonymized)) return ResponseDTO.Error("Candidate not found");
        if (string.IsNullOrWhiteSpace(m.Note)) return ResponseDTO.Error("Write what was discussed");
        if (m.ContactedAt > DateTime.UtcNow.AddHours(1)) return ResponseDTO.Error("The date can not be in the future");
        if (m.JobOpeningId.HasValue && !await _db.JobOpenings.AnyAsync(o => o.Id == m.JobOpeningId)) return ResponseDTO.Error("Job opening not found");
        _db.CandidateContactLogs.Add(new CandidateContactLogModel
        {
            CandidateId = candidateId, Channel = m.Channel, Note = RecruitmentCore.Trim(m.Note, 2000)!, JobOpeningId = m.JobOpeningId,
            ContactedAt = m.ContactedAt == default ? DateTime.UtcNow : m.ContactedAt, CreatedBy = userId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        });
        _core.Audit(RecruitmentEntity.Candidate, candidateId, "Contacted", userId, details: m.Channel.ToString());
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved");
    }

    /// <summary>
    /// BR-15: the applications, decisions and audit rows stay; the personal data, documents and free texts are removed.
    /// Not possible while an application is in progress or when the candidate was hired (employee file).
    /// </summary>
    public async Task<ResponseDTO> Anonymize(int userId, int candidateId, string? reason)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR anonymizes candidates");
        if (string.IsNullOrWhiteSpace(reason)) return ResponseDTO.Error("A reason is required");
        var c = await _db.Candidates.Include(x => x.Educations).Include(x => x.Experiences).Include(x => x.Skills).FirstOrDefaultAsync(x => x.Id == candidateId);
        if (c == null || c.IsAnonymized) return ResponseDTO.Error("Candidate not found");
        var apps = await _db.JobApplications.Where(a => a.CandidateId == candidateId).ToListAsync();
        if (apps.Any(a => !ApplicationStages.IsClosed(a.Stage))) return ResponseDTO.Error("The candidate has an application in progress");
        if (apps.Any(a => a.Stage == ApplicationStage.Hired)) return ResponseDTO.Error("The candidate was hired: the data belongs to the employee file");

        var oldEmail = c.Email;
        c.FullName = "Anonymized " + c.CandidateNumber;
        c.Email = $"anonymized-{c.Id}@invalid.local";
        c.Mobile = null;
        c.DateOfBirth = null;
        c.Nationality = null;
        c.City = null;
        c.Country = null;
        c.CurrentEmployer = null;
        c.LinkedInUrl = null;
        c.ExpectedSalary = null;
        c.IsAnonymized = true;
        c.UpdatedBy = userId;
        c.UpdatedAt = DateTime.UtcNow;
        _db.CandidateEducations.RemoveRange(c.Educations);
        _db.CandidateExperiences.RemoveRange(c.Experiences);
        _db.CandidateSkills.RemoveRange(c.Skills);
        _db.CandidateTags.RemoveRange(await _db.CandidateTags.Where(t => t.CandidateId == candidateId).ToListAsync());
        foreach (var l in await _db.CandidateContactLogs.Where(t => t.CandidateId == candidateId).ToListAsync()) l.Note = "-";
        var appIds = apps.Select(a => a.Id).ToList();
        foreach (var a in apps) { a.CoverLetter = null; a.ExpectedSalary = null; }
        foreach (var n in await _db.JobApplicationNotes.Where(x => appIds.Contains(x.ApplicationId)).ToListAsync()) n.Text = "-";
        var itemIds = await _db.PreEmploymentItems.Where(i => appIds.Contains(i.ApplicationId)).Select(i => i.Id).ToListAsync();
        var files = await _db.RecruitmentFiles.Where(f => !f.IsDeleted &&
            ((f.Entity == RecruitmentEntity.Candidate && f.EntityId == candidateId) || (f.Entity == RecruitmentEntity.PreEmploymentItem && itemIds.Contains(f.EntityId)))).ToListAsync();
        foreach (var f in files) _files.Purge(f);
        foreach (var codes in await _db.CandidateLoginCodes.Where(x => x.Email == oldEmail).ToListAsync()) _db.CandidateLoginCodes.Remove(codes);
        _core.Audit(RecruitmentEntity.Candidate, candidateId, "Anonymized", userId, reason: reason, details: $"{files.Count} file(s) removed");
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Candidate anonymized");
    }
}
