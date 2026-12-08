using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Evaluation360;
using LoqaHR.Dtos.Evaluation360;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Evaluation360;

public interface IEvaluation360Setup
{
    // Competencies & questions
    Task<ResponseDTO> GetCompetencies(bool activeOnly);
    Task<ResponseDTO> SaveCompetency(int userId, SaveEvalCompetencyDto model);
    Task<ResponseDTO> DeleteCompetency(int id);
    Task<ResponseDTO> SaveQuestion(int userId, SaveEvalQuestionDto model);
    Task<ResponseDTO> DeleteQuestion(int id);

    // Templates
    Task<ResponseDTO> GetTemplates();
    Task<ResponseDTO> GetTemplateById(int id);
    Task<ResponseDTO> SaveTemplate(int userId, SaveEvalTemplateDto model);
    Task<ResponseDTO> DeleteTemplate(int id);

    // Lookups
    Task<ResponseDTO> GetJobNames();
    Task<ResponseDTO> GetEmployeesLookup(string? search);
}

public class Evaluation360SetupRepo : IEvaluation360Setup
{
    private readonly AppDbContext _context;

    public Evaluation360SetupRepo(AppDbContext context)
    {
        _context = context;
    }

    // ================================ Competencies ================================

    public async Task<ResponseDTO> GetCompetencies(bool activeOnly)
    {
        try
        {
            var competencies = await _context.EvalCompetencies
                .Where(c => !activeOnly || c.IsActive)
                .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
                .Select(c => new EvalCompetencyDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    NameAr = c.NameAr,
                    Description = c.Description,
                    SortOrder = c.SortOrder,
                    IsActive = c.IsActive,
                    Questions = c.Questions
                        .Where(q => !activeOnly || q.IsActive)
                        .OrderBy(q => q.SortOrder)
                        .Select(q => new EvalQuestionDto
                        {
                            Id = q.Id,
                            CompetencyId = q.CompetencyId,
                            CompetencyName = c.Name,
                            Text = q.Text,
                            TextAr = q.TextAr,
                            QuestionType = q.QuestionType,
                            IsRequired = q.IsRequired,
                            SortOrder = q.SortOrder,
                            IsActive = q.IsActive
                        }).ToList()
                })
                .ToListAsync();

            return ResponseDTO.Succeeded("Done", competencies);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> SaveCompetency(int userId, SaveEvalCompetencyDto model)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(model.Name))
                return ResponseDTO.Error("Competency name is required");

            EvalCompetencyModel? entity;
            if (model.Id == 0)
            {
                entity = new EvalCompetencyModel { CreatedAt = DateTime.Now, CreatedBy = userId };
                await _context.EvalCompetencies.AddAsync(entity);
            }
            else
            {
                entity = await _context.EvalCompetencies.FirstOrDefaultAsync(x => x.Id == model.Id);
                if (entity == null) return ResponseDTO.Error("Competency not found");
            }

            entity.Name = model.Name.Trim();
            entity.NameAr = model.NameAr?.Trim();
            entity.Description = model.Description;
            entity.SortOrder = model.SortOrder;
            entity.IsActive = model.IsActive;
            entity.UpdatedAt = DateTime.Now;
            entity.UpdatedBy = userId;

            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved successfully", entity.Id);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> DeleteCompetency(int id)
    {
        try
        {
            var entity = await _context.EvalCompetencies.FirstOrDefaultAsync(x => x.Id == id);
            if (entity == null) return ResponseDTO.Error("Competency not found");

            var questionIds = await _context.EvalQuestions.Where(q => q.CompetencyId == id).Select(q => q.Id).ToListAsync();
            bool used = await _context.EvalAnswers.AnyAsync(a => questionIds.Contains(a.QuestionId))
                        || await _context.EvalTemplateQuestions.AnyAsync(t => questionIds.Contains(t.QuestionId));
            if (used)
            {
                // keep history - just deactivate
                entity.IsActive = false;
                entity.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded("Competency is used in templates/evaluations, it was deactivated instead of deleted");
            }

            _context.EvalQuestions.RemoveRange(_context.EvalQuestions.Where(q => q.CompetencyId == id));
            _context.EvalCompetencies.Remove(entity);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> SaveQuestion(int userId, SaveEvalQuestionDto model)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(model.Text))
                return ResponseDTO.Error("Question text is required");
            if (!await _context.EvalCompetencies.AnyAsync(c => c.Id == model.CompetencyId))
                return ResponseDTO.Error("Competency not found");

            EvalQuestionModel? entity;
            if (model.Id == 0)
            {
                entity = new EvalQuestionModel { CreatedAt = DateTime.Now, CreatedBy = userId };
                await _context.EvalQuestions.AddAsync(entity);
            }
            else
            {
                entity = await _context.EvalQuestions.FirstOrDefaultAsync(x => x.Id == model.Id);
                if (entity == null) return ResponseDTO.Error("Question not found");

                bool answered = await _context.EvalAnswers.AnyAsync(a => a.QuestionId == model.Id);
                if (answered && entity.QuestionType != model.QuestionType)
                    return ResponseDTO.Error("Question type can not be changed after it has been answered");
            }

            entity.CompetencyId = model.CompetencyId;
            entity.Text = model.Text.Trim();
            entity.TextAr = model.TextAr?.Trim();
            entity.QuestionType = model.QuestionType;
            entity.IsRequired = model.IsRequired;
            entity.SortOrder = model.SortOrder;
            entity.IsActive = model.IsActive;
            entity.UpdatedAt = DateTime.Now;
            entity.UpdatedBy = userId;

            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved successfully", entity.Id);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> DeleteQuestion(int id)
    {
        try
        {
            var entity = await _context.EvalQuestions.FirstOrDefaultAsync(x => x.Id == id);
            if (entity == null) return ResponseDTO.Error("Question not found");

            bool used = await _context.EvalAnswers.AnyAsync(a => a.QuestionId == id)
                        || await _context.EvalTemplateQuestions.AnyAsync(t => t.QuestionId == id);
            if (used)
            {
                entity.IsActive = false;
                entity.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded("Question is used in templates/evaluations, it was deactivated instead of deleted");
            }

            _context.EvalQuestions.Remove(entity);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    // ================================== Templates ==================================

    public async Task<ResponseDTO> GetTemplates()
    {
        try
        {
            var templates = await _context.EvalTemplates
                .OrderBy(t => t.Name)
                .Select(t => new EvalTemplateListDto
                {
                    Id = t.Id,
                    Name = t.Name,
                    Description = t.Description,
                    IsActive = t.IsActive,
                    JobNames = t.Jobs.Select(j => j.JobName).ToList(),
                    QuestionsCount = t.Questions.Count,
                    TotalWeight = t.RaterRules.Sum(r => r.Weight),
                    RaterTypes = t.RaterRules.Select(r => r.RaterType).ToList()
                })
                .ToListAsync();

            return ResponseDTO.Succeeded("Done", templates);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> GetTemplateById(int id)
    {
        try
        {
            var t = await _context.EvalTemplates
                .Include(x => x.Jobs)
                .Include(x => x.RaterRules)
                .Include(x => x.Questions).ThenInclude(q => q.Question).ThenInclude(q => q!.Competency)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);
            if (t == null) return ResponseDTO.Error("Template not found");

            var dto = new EvalTemplateDto
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                IsActive = t.IsActive,
                IsUsedInActiveCycle = await IsUsedInOpenCycle(t.Id),
                JobNames = t.Jobs.Select(j => j.JobName).OrderBy(j => j).ToList(),
                Questions = t.Questions.OrderBy(q => q.SortOrder).Select(q => new EvalTemplateQuestionItemDto
                {
                    QuestionId = q.QuestionId,
                    SortOrder = q.SortOrder,
                    Text = q.Question?.Text,
                    CompetencyName = q.Question?.Competency?.Name
                }).ToList(),
                RaterRules = t.RaterRules.OrderBy(r => (int)r.RaterType).Select(r => new EvalRaterRuleDto
                {
                    Id = r.Id,
                    RaterType = r.RaterType,
                    Weight = r.Weight,
                    MinRaters = r.MinRaters,
                    MaxRaters = r.MaxRaters,
                    PeerScope = r.PeerScope,
                    RaterJobNames = SplitJobs(r.RaterJobNames)
                }).ToList()
            };

            return ResponseDTO.Succeeded("Done", dto);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> SaveTemplate(int userId, SaveEvalTemplateDto model)
    {
        try
        {
            // ---------- validation ----------
            if (string.IsNullOrWhiteSpace(model.Name))
                return ResponseDTO.Error("Template name is required");
            if (model.Questions == null || model.Questions.Count == 0)
                return ResponseDTO.Error("Select at least one question");
            if (model.RaterRules == null || model.RaterRules.Count == 0)
                return ResponseDTO.Error("Add at least one rater group");
            if (model.RaterRules.GroupBy(r => r.RaterType).Any(g => g.Count() > 1))
                return ResponseDTO.Error("Each rater group can be added only once");
            if (model.RaterRules.Any(r => r.Weight < 0 || r.MinRaters < 0 || r.MaxRaters < 0))
                return ResponseDTO.Error("Weights and rater counts can not be negative");
            if (model.RaterRules.Any(r => r.MaxRaters > 0 && r.MinRaters > r.MaxRaters))
                return ResponseDTO.Error("Minimum raters can not be greater than maximum raters");

            decimal totalWeight = model.RaterRules.Sum(r => r.Weight);
            if (totalWeight != 100m)
                return ResponseDTO.Error($"Total weight of rater groups must be 100% (current {totalWeight}%)");

            var questionIds = model.Questions.Select(q => q.QuestionId).Distinct().ToList();
            int existingQuestions = await _context.EvalQuestions.CountAsync(q => questionIds.Contains(q.Id));
            if (existingQuestions != questionIds.Count)
                return ResponseDTO.Error("Some selected questions do not exist");

            var jobNames = (model.JobNames ?? new List<string>())
                .Where(j => !string.IsNullOrWhiteSpace(j))
                .Select(j => j.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (model.IsActive && jobNames.Count > 0)
            {
                // compared in memory so it is case-insensitive whatever the database collation is
                var otherJobs = await _context.EvalTemplateJobs
                    .Where(j => j.TemplateId != model.Id && j.Template!.IsActive)
                    .Select(j => new { j.JobName, TemplateName = j.Template!.Name })
                    .ToListAsync();
                var conflicts = otherJobs
                    .Where(j => jobNames.Contains(j.JobName.Trim(), StringComparer.OrdinalIgnoreCase))
                    .Select(j => j.JobName + " (" + j.TemplateName + ")")
                    .ToList();
                if (conflicts.Count > 0)
                    return ResponseDTO.Error("These jobs are already linked to another active template: " + string.Join(", ", conflicts));
            }

            // ---------- save ----------
            EvalTemplateModel? entity;
            bool locked = false;
            if (model.Id == 0)
            {
                entity = new EvalTemplateModel { CreatedAt = DateTime.Now, CreatedBy = userId };
                await _context.EvalTemplates.AddAsync(entity);
            }
            else
            {
                entity = await _context.EvalTemplates
                    .Include(t => t.Jobs).Include(t => t.Questions).Include(t => t.RaterRules)
                    .FirstOrDefaultAsync(t => t.Id == model.Id);
                if (entity == null) return ResponseDTO.Error("Template not found");

                locked = await IsUsedInOpenCycle(entity.Id);
                if (locked && !SameStructure(entity, model))
                    return ResponseDTO.Error("Template is used in an active cycle: questions and rater rules can not be changed until the cycle is closed");

                // FK delete behaviour is NoAction in this project -> remove children explicitly
                _context.EvalTemplateJobs.RemoveRange(entity.Jobs);
                if (!locked)
                {
                    _context.EvalTemplateQuestions.RemoveRange(entity.Questions);
                    _context.EvalTemplateRaterRules.RemoveRange(entity.RaterRules);
                }
                await _context.SaveChangesAsync();
            }

            entity.Name = model.Name.Trim();
            entity.Description = model.Description;
            entity.IsActive = model.IsActive;
            entity.UpdatedAt = DateTime.Now;
            entity.UpdatedBy = userId;

            if (entity.Id == 0)
                await _context.SaveChangesAsync();

            foreach (var job in jobNames)
            {
                await _context.EvalTemplateJobs.AddAsync(new EvalTemplateJobModel
                {
                    TemplateId = entity.Id,
                    JobName = job,
                    CreatedAt = DateTime.Now,
                    CreatedBy = userId
                });
            }

            if (!locked)
            {
                int order = 1;
                foreach (var q in model.Questions.GroupBy(q => q.QuestionId).Select(g => g.First()).OrderBy(q => q.SortOrder))
                {
                    await _context.EvalTemplateQuestions.AddAsync(new EvalTemplateQuestionModel
                    {
                        TemplateId = entity.Id,
                        QuestionId = q.QuestionId,
                        SortOrder = q.SortOrder > 0 ? q.SortOrder : order,
                        CreatedAt = DateTime.Now,
                        CreatedBy = userId
                    });
                    order++;
                }

                foreach (var r in model.RaterRules)
                {
                    await _context.EvalTemplateRaterRules.AddAsync(new EvalTemplateRaterRuleModel
                    {
                        TemplateId = entity.Id,
                        RaterType = r.RaterType,
                        Weight = r.Weight,
                        MinRaters = r.RaterType is EvalRaterType.Self or EvalRaterType.Manager or EvalRaterType.SecondLevelManager
                            ? Math.Min(r.MinRaters, 1)
                            : r.MinRaters,
                        MaxRaters = r.RaterType is EvalRaterType.Self or EvalRaterType.Manager or EvalRaterType.SecondLevelManager
                            ? 1
                            : r.MaxRaters,
                        PeerScope = r.RaterType == EvalRaterType.Peer ? (r.PeerScope ?? EvalPeerScope.SameDepartment) : null,
                        RaterJobNames = r.RaterType == EvalRaterType.Peer ? JoinJobs(r.RaterJobNames) : null,
                        CreatedAt = DateTime.Now,
                        CreatedBy = userId
                    });
                }
            }

            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved successfully", entity.Id);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> DeleteTemplate(int id)
    {
        try
        {
            var entity = await _context.EvalTemplates
                .Include(t => t.Jobs).Include(t => t.Questions).Include(t => t.RaterRules)
                .FirstOrDefaultAsync(t => t.Id == id);
            if (entity == null) return ResponseDTO.Error("Template not found");

            if (await _context.EvalParticipants.AnyAsync(p => p.TemplateId == id))
            {
                entity.IsActive = false;
                entity.UpdatedAt = DateTime.Now;
                await _context.SaveChangesAsync();
                return ResponseDTO.Succeeded("Template is used in evaluation cycles, it was deactivated instead of deleted");
            }

            _context.EvalTemplateJobs.RemoveRange(entity.Jobs);
            _context.EvalTemplateQuestions.RemoveRange(entity.Questions);
            _context.EvalTemplateRaterRules.RemoveRange(entity.RaterRules);
            _context.EvalTemplates.Remove(entity);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    // =================================== Lookups ===================================

    public async Task<ResponseDTO> GetJobNames()
    {
        try
        {
            var jobs = await _context.Users
                .Where(u => u.JobName != null && u.JobName != "")
                .GroupBy(u => u.JobName!)
                .Select(g => new EvalJobNameDto { JobName = g.Key, EmployeesCount = g.Count() })
                .ToListAsync();

            var links = await _context.EvalTemplateJobs
                .Where(j => j.Template!.IsActive)
                .Select(j => new { j.JobName, j.TemplateId, TemplateName = j.Template!.Name })
                .ToListAsync();

            foreach (var job in jobs)
            {
                var link = links.FirstOrDefault(l => string.Equals(l.JobName, job.JobName, StringComparison.OrdinalIgnoreCase));
                if (link != null)
                {
                    job.TemplateId = link.TemplateId;
                    job.TemplateName = link.TemplateName;
                }
            }

            return ResponseDTO.Succeeded("Done", jobs.OrderBy(j => j.JobName).ToList());
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> GetEmployeesLookup(string? search)
    {
        try
        {
            var query = _context.Users.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                query = query.Where(u => u.FirstName.Contains(s)
                                         || (u.LastName != null && u.LastName.Contains(s))
                                         || (u.UniqueId != null && u.UniqueId.Contains(s)));
            }

            var data = await query
                .OrderBy(u => u.FirstName)
                .Take(50)
                .Select(u => new EvalEmployeeLookupDto
                {
                    Id = u.Id,
                    Name = (u.FirstName + " " + (u.LastName ?? "")).Trim(),
                    Code = u.UniqueId,
                    JobName = u.JobName,
                    DepartmentCode = u.DepartmentCode
                })
                .ToListAsync();

            return ResponseDTO.Succeeded("Done", data);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    // =================================== Helpers ===================================

    private Task<bool> IsUsedInOpenCycle(int templateId) =>
        _context.EvalParticipants.AnyAsync(p => p.TemplateId == templateId && p.Cycle!.Status == EvalCycleStatus.Active);

    private static bool SameStructure(EvalTemplateModel entity, SaveEvalTemplateDto model)
    {
        var q1 = entity.Questions.Select(q => q.QuestionId).OrderBy(x => x).ToList();
        var q2 = model.Questions.Select(q => q.QuestionId).Distinct().OrderBy(x => x).ToList();
        if (!q1.SequenceEqual(q2)) return false;

        var r1 = entity.RaterRules.OrderBy(r => r.RaterType).Select(r => $"{r.RaterType}|{r.Weight:0.##}").ToList();
        var r2 = model.RaterRules.OrderBy(r => r.RaterType).Select(r => $"{r.RaterType}|{r.Weight:0.##}").ToList();
        return r1.SequenceEqual(r2);
    }

    internal static List<string> SplitJobs(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? new List<string>()
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();

    private static string? JoinJobs(List<string>? jobs)
    {
        var clean = (jobs ?? new List<string>()).Where(j => !string.IsNullOrWhiteSpace(j)).Select(j => j.Trim()).Distinct().ToList();
        return clean.Count == 0 ? null : string.Join(",", clean);
    }
}
