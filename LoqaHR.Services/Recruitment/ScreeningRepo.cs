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

public interface IScreeningRepo
{
    Task<ResponseDTO> GetTemplates();
    Task<ResponseDTO> SaveTemplate(int userId, ScreeningTemplateDto model);
    Task<ResponseDTO> DeleteTemplate(int userId, int id);

    Task<ResponseDTO> GetForm(int userId, int applicationId);
    Task<ResponseDTO> Save(int userId, SaveScreeningDto model);

    Task<ScreeningTemplateModel> EnsureDefaultTemplateAsync(int tenantId);
}

/// <summary>
/// Weighted screening (section 9). The score and the suggestions help the recruiter; the decision
/// (shortlist / hold / reject) is always a user action, never automatic.
/// </summary>
public class ScreeningRepo : IScreeningRepo
{
    private readonly AppDbContext _db;
    private readonly RecruitmentCore _core;

    private readonly RecruitmentMessaging? _msg;

    public ScreeningRepo(RecruitmentCore core, RecruitmentMessaging? msg = null)
    {
        _core = core;
        _db = core.Db;
        _msg = msg;
    }

    // ------------------------------------------------------------------ templates (HR)

    /// <summary>Default weights of the requirement document (editable afterwards).</summary>
    public async Task<ScreeningTemplateModel> EnsureDefaultTemplateAsync(int tenantId)
    {
        var t = await _db.ScreeningTemplates.Include(x => x.Criteria).Where(x => x.IsActive).OrderByDescending(x => x.IsDefault).ThenBy(x => x.Id).FirstOrDefaultAsync();
        if (t != null) return t;
        var now = DateTime.UtcNow;
        t = new ScreeningTemplateModel { Name = "Standard screening", NameAr = "الفرز القياسي", IsDefault = true, IsActive = true, TenantId = tenantId, CreatedAt = now, UpdatedAt = now };
        int order = 0;
        foreach (var (name, ar, type, w) in new[]
        {
            ("Qualification", "المؤهل", ScreeningCriterionType.Qualification, 15m),
            ("Experience", "الخبرة", ScreeningCriterionType.Experience, 25m),
            ("Technical skills", "المهارات الفنية", ScreeningCriterionType.TechnicalSkills, 25m),
            ("Communication", "التواصل", ScreeningCriterionType.Communication, 15m),
            ("Certifications", "الشهادات", ScreeningCriterionType.Certification, 10m),
            ("Languages", "اللغات", ScreeningCriterionType.Language, 10m),
        })
            t.Criteria.Add(new ScreeningCriterionModel { Template = t, Name = name, NameAr = ar, Type = type, Weight = w, SortOrder = ++order, TenantId = tenantId, CreatedAt = now, UpdatedAt = now });
        _db.ScreeningTemplates.Add(t);
        await _db.SaveChangesAsync();
        return t;
    }

    public async Task<ResponseDTO> GetTemplates()
    {
        await EnsureDefaultTemplateAsync(_core.TenantId);
        var list = await _db.ScreeningTemplates.Include(x => x.Criteria).OrderByDescending(x => x.IsDefault).ThenBy(x => x.Name).ToListAsync();
        var ids = list.Select(t => (int?)t.Id).ToList();
        var used = await _db.JobOpenings.Where(o => ids.Contains(o.ScreeningTemplateId)).Select(o => o.ScreeningTemplateId!.Value).ToListAsync();
        return ResponseDTO.Succeeded("Done", list.Select(t => new ScreeningTemplateDto
        {
            Id = t.Id, Name = t.Name, NameAr = t.NameAr, Description = t.Description, IsDefault = t.IsDefault, IsActive = t.IsActive,
            TotalWeight = t.Criteria.Sum(c => c.Weight), UsedBy = used.Count(u => u == t.Id),
            Criteria = t.Criteria.OrderBy(c => c.SortOrder).Select(c => new ScreeningCriterionDto
            { Id = c.Id, Name = c.Name, NameAr = c.NameAr, Type = c.Type, Weight = c.Weight, SortOrder = c.SortOrder, Hint = c.Hint }).ToList()
        }).ToList());
    }

    public async Task<ResponseDTO> SaveTemplate(int userId, ScreeningTemplateDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR can change screening templates");
        var e = new List<string>();
        if (string.IsNullOrWhiteSpace(m.Name)) e.Add("Name is required");
        if (m.Criteria.Count == 0) e.Add("Add at least one criterion");
        if (m.Criteria.Any(c => string.IsNullOrWhiteSpace(c.Name))) e.Add("Each criterion needs a name");
        if (m.Criteria.Any(c => c.Weight <= 0 || c.Weight > 100)) e.Add("Weights must be between 1 and 100");
        if (m.Criteria.Count > 0 && m.Criteria.Sum(c => c.Weight) != 100) e.Add($"The total of the weights must be 100 (now {m.Criteria.Sum(c => c.Weight):0.##})");
        if (e.Count > 0) return ResponseDTO.ErrorData("Invalid template", e);

        ScreeningTemplateModel? t;
        var now = DateTime.UtcNow;
        if (m.Id == 0)
        {
            t = new ScreeningTemplateModel { CreatedBy = userId, CreatedAt = now, TenantId = _core.TenantId };
            _db.ScreeningTemplates.Add(t);
        }
        else
        {
            t = await _db.ScreeningTemplates.Include(x => x.Criteria).FirstOrDefaultAsync(x => x.Id == m.Id);
            if (t == null) return ResponseDTO.Error("Template not found");
        }
        t.Name = m.Name.Trim();
        t.NameAr = RecruitmentCore.Trim(m.NameAr, 150);
        t.Description = RecruitmentCore.Trim(m.Description, 500);
        t.IsActive = m.IsActive || m.IsDefault;
        t.UpdatedBy = userId;
        t.UpdatedAt = now;

        // criteria: update / add / remove (scores already given keep a copy of name + weight)
        var keep = m.Criteria.Where(c => c.Id > 0).Select(c => c.Id).ToHashSet();
        foreach (var old in t.Criteria.Where(c => !keep.Contains(c.Id)).ToList())
        {
            t.Criteria.Remove(old);
            _db.ScreeningCriteria.Remove(old);
        }
        int order = 0;
        foreach (var c in m.Criteria)
        {
            var row = c.Id > 0 ? t.Criteria.FirstOrDefault(x => x.Id == c.Id) : null;
            if (row == null)
            {
                row = new ScreeningCriterionModel { Template = t, TenantId = t.TenantId, CreatedBy = userId, CreatedAt = now };
                t.Criteria.Add(row);
                if (t.Id > 0) _db.ScreeningCriteria.Add(row);
            }
            row.Name = c.Name.Trim();
            row.NameAr = RecruitmentCore.Trim(c.NameAr, 120);
            row.Type = c.Type;
            row.Weight = c.Weight;
            row.SortOrder = ++order;
            row.Hint = RecruitmentCore.Trim(c.Hint, 300);
            row.UpdatedAt = now;
        }

        if (m.IsDefault)
        {
            foreach (var other in await _db.ScreeningTemplates.Where(x => x.IsDefault && x.Id != t.Id).ToListAsync()) other.IsDefault = false;
            t.IsDefault = true;
        }
        await _db.SaveChangesAsync();
        _core.Audit(RecruitmentEntity.Setup, t.Id, m.Id == 0 ? "ScreeningTemplateCreated" : "ScreeningTemplateUpdated", userId, details: t.Name);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved", t.Id);
    }

    public async Task<ResponseDTO> DeleteTemplate(int userId, int id)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR can change screening templates");
        var t = await _db.ScreeningTemplates.Include(x => x.Criteria).FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return ResponseDTO.Error("Template not found");
        if (t.IsDefault) return ResponseDTO.Error("The default template can not be deleted");
        bool used = await _db.JobOpenings.AnyAsync(o => o.ScreeningTemplateId == id) || await _db.ApplicationScreenings.AnyAsync(s => s.TemplateId == id);
        if (used)
        {
            t.IsActive = false;   // history keeps its link
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("The template is used: it was deactivated");
        }
        _db.ScreeningCriteria.RemoveRange(t.Criteria);
        _db.ScreeningTemplates.Remove(t);
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Deleted");
    }

    // ------------------------------------------------------------------ screening of an application

    public async Task<ResponseDTO> GetForm(int userId, int applicationId)
    {
        var scope = await _core.ScopeAsync(userId);
        var a = await _core.VisibleApplications(scope).Include(x => x.JobOpening).Include(x => x.Candidate).FirstOrDefaultAsync(x => x.Id == applicationId);
        if (a == null) return ResponseDTO.Error("Application not found");

        var saved = await _db.ApplicationScreenings.Include(s => s.Scores).FirstOrDefaultAsync(s => s.ApplicationId == applicationId);
        var o = a.JobOpening!;
        ScreeningTemplateModel? t = null;
        if (saved?.TemplateId != null) t = await _db.ScreeningTemplates.Include(x => x.Criteria).FirstOrDefaultAsync(x => x.Id == saved.TemplateId);
        if (t == null && o.ScreeningTemplateId.HasValue) t = await _db.ScreeningTemplates.Include(x => x.Criteria).FirstOrDefaultAsync(x => x.Id == o.ScreeningTemplateId);
        t ??= await EnsureDefaultTemplateAsync(a.TenantId);

        var req = o.RequisitionId.HasValue ? await _db.JobRequisitions.FirstOrDefaultAsync(r => r.Id == o.RequisitionId) : null;
        var cand = a.Candidate!;
        var educations = await _db.CandidateEducations.Where(x => x.CandidateId == cand.Id).ToListAsync();
        var skills = await _db.CandidateSkills.Where(x => x.CandidateId == cand.Id).ToListAsync();

        var dto = new ScreeningFormDto
        {
            ApplicationId = a.Id,
            TemplateId = t.Id,
            TemplateName = t.Name,
            Saved = saved != null,
            TotalScore = saved?.TotalScore ?? 0,
            Recommendation = saved?.Recommendation,
            Notes = saved?.Notes,
            ScoredAt = saved?.ScoredAt,
            CanEdit = RecruitmentCore.CanManageOpening(scope, o) && !ApplicationStages.IsClosed(a.Stage)
                      && Array.IndexOf(ApplicationStages.SystemOnly, a.Stage) < 0
        };
        if (saved?.ScoredBy != null) dto.ScoredByName = RecruitmentCore.Name(await _core.UserNamesAsync(new[] { saved.ScoredBy }), saved.ScoredBy);

        // saved scores are shown as they were given; criteria added later are added empty
        foreach (var c in t.Criteria.OrderBy(c => c.SortOrder))
        {
            var sc = saved?.Scores.FirstOrDefault(x => x.CriterionId == c.Id);
            var line = new ScreeningLineDto
            {
                CriterionId = c.Id, Name = c.Name, NameAr = c.NameAr, Type = c.Type, Weight = sc?.Weight ?? c.Weight, Hint = c.Hint,
                Score = sc?.Score, Comment = sc?.Comment
            };
            Suggest(line, o, req, cand, educations, skills);
            dto.Lines.Add(line);
        }
        if (saved != null)
            foreach (var sc in saved.Scores.Where(x => x.CriterionId == null || t.Criteria.All(c => c.Id != x.CriterionId)))
                dto.Lines.Add(new ScreeningLineDto { CriterionId = sc.CriterionId, Name = sc.CriterionName, Type = sc.Type, Weight = sc.Weight, Score = sc.Score, Comment = sc.Comment });
        return ResponseDTO.Succeeded("Done", dto);
    }

    public async Task<ResponseDTO> Save(int userId, SaveScreeningDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsTeam) return ResponseDTO.Error("Only the recruitment team can screen candidates");
        var a = await _core.VisibleApplications(scope).Include(x => x.JobOpening).FirstOrDefaultAsync(x => x.Id == m.ApplicationId);
        if (a == null) return ResponseDTO.Error("Application not found");
        if (!RecruitmentCore.CanManageOpening(scope, a.JobOpening!)) return ResponseDTO.Error("You can not manage this job opening");
        if (ApplicationStages.IsClosed(a.Stage) || Array.IndexOf(ApplicationStages.SystemOnly, a.Stage) >= 0)
            return ResponseDTO.Error("The screening can not be changed at this stage");

        var form = (ScreeningFormDto)(await GetForm(userId, m.ApplicationId)).Data!;
        var e = new List<string>();
        foreach (var line in form.Lines.Where(l => l.CriterionId.HasValue))
        {
            var input = m.Scores.FirstOrDefault(s => s.CriterionId == line.CriterionId);
            if (input == null || input.Score < 1 || input.Score > 5) e.Add($"Give a score from 1 to 5 to \"{line.Name}\"");
        }
        bool needsReason = m.ApplyToStage && m.Recommendation != ScreeningRecommendation.Shortlist;
        if (needsReason && string.IsNullOrWhiteSpace(m.Notes)) e.Add("Write the reason in the notes (it is saved with the stage change)");
        if (e.Count > 0) return ResponseDTO.ErrorData("The screening is not complete", e);

        var now = DateTime.UtcNow;
        var s = await _db.ApplicationScreenings.Include(x => x.Scores).FirstOrDefaultAsync(x => x.ApplicationId == a.Id);
        bool isNew = s == null;
        if (s == null)
        {
            s = new ApplicationScreeningModel { ApplicationId = a.Id, TenantId = a.TenantId, CreatedBy = userId, CreatedAt = now };
            _db.ApplicationScreenings.Add(s);
        }
        s.TemplateId = form.TemplateId;
        foreach (var old in s.Scores.ToList()) { s.Scores.Remove(old); if (old.Id > 0) _db.ApplicationScreeningScores.Remove(old); }
        foreach (var line in form.Lines.Where(l => l.CriterionId.HasValue))
        {
            var input = m.Scores.First(x => x.CriterionId == line.CriterionId);
            var row = new ApplicationScreeningScoreModel
            {
                Screening = s, CriterionId = line.CriterionId, CriterionName = line.Name, Type = line.Type, Weight = line.Weight,
                Score = input.Score, Comment = RecruitmentCore.Trim(input.Comment, 500), TenantId = a.TenantId, CreatedAt = now, UpdatedAt = now
            };
            s.Scores.Add(row);
            if (!isNew) _db.ApplicationScreeningScores.Add(row);
        }
        s.TotalScore = Total(s.Scores.Select(x => (x.Weight, x.Score)));
        s.Recommendation = m.Recommendation;
        s.Notes = RecruitmentCore.Trim(m.Notes, 2000);
        s.ScoredBy = userId;
        s.ScoredAt = now;
        s.UpdatedBy = userId;
        s.UpdatedAt = now;

        _core.Audit(RecruitmentEntity.Application, a.Id, "Screened", userId, to: m.Recommendation.ToString(), reason: m.Notes, details: $"score {s.TotalScore:0.##}");
        if (m.ApplyToStage)
        {
            var target = m.Recommendation switch
            {
                ScreeningRecommendation.Shortlist => ApplicationStage.Shortlisted,
                ScreeningRecommendation.Hold => ApplicationStage.OnHold,
                _ => ApplicationStage.Rejected
            };
            if (target == ApplicationStage.Shortlisted) _core.AdvanceStage(a, target, userId, "Screening: shortlist");
            else if (ApplicationStages.Allowed(a).Contains(target)) _core.SetStage(a, target, userId, m.Notes);
        }
        await _db.SaveChangesAsync();
        if (m.ApplyToStage && m.NotifyCandidate && a.Stage == ApplicationStage.Rejected && _msg != null && await _msg.CandidateRejectedAsync(_db, a))
        {
            _core.Audit(RecruitmentEntity.Application, a.Id, "RejectionEmailSent", userId);
            await _db.SaveChangesAsync();
        }
        return ResponseDTO.Succeeded("Screening saved", new { s.TotalScore, a.Stage });
    }

    /// <summary>Weighted total on 100: sum(weight × score / 5) / sum(weights) × 100.</summary>
    public static decimal Total(IEnumerable<(decimal weight, int score)> lines)
    {
        var l = lines.ToList();
        var w = l.Sum(x => x.weight);
        if (w <= 0) return 0;
        return Math.Round(l.Sum(x => x.weight * x.score / 5m) / w * 100m, 2);
    }

    // ------------------------------------------------------------------ suggestions (assistive only)

    private static void Suggest(ScreeningLineDto line, JobOpeningModel o, JobRequisitionModel? req, CandidateModel c,
        List<CandidateEducationModel> educations, List<CandidateSkillModel> skills)
    {
        switch (line.Type)
        {
            case ScreeningCriterionType.Experience:
            {
                var min = o.MinExperienceYears ?? req?.MinExperienceYears;
                var years = c.TotalExperienceYears;
                if (years == null) { Set(line, null, "Experience not given in the profile", "لم يذكر المرشح سنوات الخبرة"); break; }
                if (!min.HasValue || min.Value == 0) { Set(line, years >= 5 ? 5 : years >= 3 ? 4 : years >= 1 ? 3 : 2, $"{years:0.#} years (no minimum)", $"{years:0.#} سنوات (بدون حد أدنى)"); break; }
                var r = years.Value / min.Value;
                Set(line, r >= 1.5m ? 5 : r >= 1 ? 4 : r >= 0.75m ? 3 : r >= 0.5m ? 2 : 1, $"{years:0.#} years, {min} required", $"{years:0.#} سنوات، المطلوب {min}");
                break;
            }
            case ScreeningCriterionType.Qualification:
            {
                var best = educations.OrderByDescending(e => e.GraduationYear).FirstOrDefault();
                if (best == null) Set(line, 2, "No education in the profile", "لا يوجد مؤهل في الملف");
                else Set(line, 4, $"{best.Degree}{(best.Major != null ? " - " + best.Major : "")}{(best.University != null ? ", " + best.University : "")}",
                    $"{best.Degree}{(best.Major != null ? " - " + best.Major : "")}{(best.University != null ? "، " + best.University : "")}");
                break;
            }
            case ScreeningCriterionType.Language:
                Match(line, req?.Languages, skills.Where(s => s.Kind == CandidateSkillKind.Language).Select(s => s.Name).ToList(), "languages", "اللغات");
                break;
            case ScreeningCriterionType.Certification:
                Match(line, req?.Certifications, skills.Where(s => s.Kind is CandidateSkillKind.Certification or CandidateSkillKind.License).Select(s => s.Name).ToList(), "certifications", "الشهادات");
                break;
            case ScreeningCriterionType.TechnicalSkills:
                Match(line, req?.Skills, skills.Where(s => s.Kind == CandidateSkillKind.Skill).Select(s => s.Name).ToList(), "skills", "المهارات");
                break;
        }
    }

    private static void Match(ScreeningLineDto line, string? required, List<string> has, string en, string ar)
    {
        var need = Words(required);
        if (need.Count == 0)
        {
            if (has.Count == 0) Set(line, null, $"No {en} in the profile", $"لا توجد {ar} في الملف");
            else Set(line, has.Count >= 3 ? 4 : 3, string.Join(", ", has), string.Join("، ", has));
            return;
        }
        var found = need.Where(n => has.Any(h => h.Contains(n, StringComparison.OrdinalIgnoreCase) || n.Contains(h, StringComparison.OrdinalIgnoreCase))).ToList();
        decimal r = (decimal)found.Count / need.Count;
        Set(line, r >= 1 ? 5 : r >= 0.66m ? 4 : r >= 0.33m ? 3 : found.Count > 0 ? 2 : 1,
            $"{found.Count} of {need.Count} required {en} ({string.Join(", ", need)})",
            $"{found.Count} من {need.Count} {ar} مطلوبة ({string.Join("، ", need)})");
    }

    private static List<string> Words(string? s) =>
        string.IsNullOrWhiteSpace(s) ? new List<string>()
            : s.Split(new[] { ',', '،', ';', '/', '\n', '|' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
               .Where(w => w.Length >= 2 && w.Length <= 40).Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToList();

    private static void Set(ScreeningLineDto l, int? score, string en, string ar)
    {
        l.SuggestedScore = score;
        l.SuggestionReason = en;
        l.SuggestionReasonAr = ar;
    }
}
