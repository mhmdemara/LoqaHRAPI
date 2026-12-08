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

/// <summary>Everything the rater (any employee) does: list his evaluations, open the form, save / submit.</summary>
public interface IEvaluation360Rater
{
    Task<ResponseDTO> GetMyEvaluations(int userId);
    Task<ResponseDTO> GetForm(int userId, int assignmentId);
    Task<ResponseDTO> SaveEvaluation(int userId, SaveEvaluationDto model);
}

public class Evaluation360RaterRepo : IEvaluation360Rater
{
    private readonly AppDbContext _context;

    public Evaluation360RaterRepo(AppDbContext context)
    {
        _context = context;
    }

    public async Task<ResponseDTO> GetMyEvaluations(int userId)
    {
        try
        {
            var data = await _context.EvalAssignments
                .Where(a => a.RaterId == userId && a.Participant!.Cycle!.Status == EvalCycleStatus.Active)
                .OrderBy(a => a.Status).ThenBy(a => a.RaterType).ThenBy(a => a.Participant!.Employee!.FirstName)
                .Select(a => new MyEvaluationDto
                {
                    AssignmentId = a.Id,
                    CycleId = a.Participant!.CycleId,
                    CycleName = a.Participant.Cycle!.Name,
                    EndDate = a.Participant.Cycle.EndDate,
                    EmployeeId = a.Participant.EmployeeId,
                    EmployeeName = a.Participant.Employee!.FirstName + " " + (a.Participant.Employee.LastName ?? ""),
                    EmployeeJobName = a.Participant.Employee.JobName,
                    EmployeeImgUrl = a.Participant.Employee.ImgUrl,
                    RaterType = a.RaterType,
                    Status = a.Status,
                    SubmittedAt = a.SubmittedAt
                })
                .ToListAsync();

            return ResponseDTO.Succeeded("Done", data);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> GetForm(int userId, int assignmentId)
    {
        try
        {
            var assignment = await _context.EvalAssignments
                .Include(a => a.Participant).ThenInclude(p => p!.Cycle)
                .Include(a => a.Participant).ThenInclude(p => p!.Employee)
                .Include(a => a.Answers)
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == assignmentId);

            if (assignment == null || assignment.RaterId != userId)
                return ResponseDTO.Error("Evaluation not found");

            var participant = assignment.Participant!;
            var cycle = participant.Cycle!;

            var questions = await LoadTemplateQuestions(participant.TemplateId);
            var answers = assignment.Answers.ToDictionary(a => a.QuestionId);

            var form = new EvalFormDto
            {
                AssignmentId = assignment.Id,
                CycleName = cycle.Name,
                EndDate = cycle.EndDate,
                RatingScale = cycle.RatingScale,
                EmployeeName = participant.Employee == null ? "" : (participant.Employee.FirstName + " " + participant.Employee.LastName).Trim(),
                EmployeeJobName = participant.Employee?.JobName,
                RaterType = assignment.RaterType,
                Status = assignment.Status,
                OverallComment = assignment.OverallComment,
                IsReadOnly = assignment.Status == EvalAssignmentStatus.Submitted || !IsOpen(cycle),
                Competencies = questions
                    .GroupBy(q => new { q.CompetencyId, q.CompetencyName, q.CompetencyNameAr, q.CompetencyDescription, q.CompetencySort })
                    .OrderBy(g => g.Key.CompetencySort).ThenBy(g => g.Key.CompetencyName)
                    .Select(g => new EvalFormCompetencyDto
                    {
                        CompetencyId = g.Key.CompetencyId,
                        Name = g.Key.CompetencyName,
                        NameAr = g.Key.CompetencyNameAr,
                        Description = g.Key.CompetencyDescription,
                        Questions = g.OrderBy(q => q.SortOrder).Select(q => new EvalFormQuestionDto
                        {
                            QuestionId = q.QuestionId,
                            Text = q.Text,
                            TextAr = q.TextAr,
                            QuestionType = q.QuestionType,
                            IsRequired = q.IsRequired,
                            Score = answers.TryGetValue(q.QuestionId, out var a1) ? a1.Score : null,
                            Comment = answers.TryGetValue(q.QuestionId, out var a2) ? a2.Comment : null
                        }).ToList()
                    }).ToList()
            };

            return ResponseDTO.Succeeded("Done", form);
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    public async Task<ResponseDTO> SaveEvaluation(int userId, SaveEvaluationDto model)
    {
        try
        {
            var assignment = await _context.EvalAssignments
                .Include(a => a.Participant).ThenInclude(p => p!.Cycle)
                .Include(a => a.Answers)
                .FirstOrDefaultAsync(a => a.Id == model.AssignmentId);

            if (assignment == null || assignment.RaterId != userId)
                return ResponseDTO.Error("Evaluation not found");

            var cycle = assignment.Participant!.Cycle!;
            if (!IsOpen(cycle))
                return ResponseDTO.Error("This evaluation cycle is not open");
            if (assignment.Status == EvalAssignmentStatus.Submitted)
                return ResponseDTO.Error("Evaluation already submitted");

            var questions = (await LoadTemplateQuestions(assignment.Participant.TemplateId)).ToDictionary(q => q.QuestionId);
            var incoming = (model.Answers ?? new List<EvalAnswerItemDto>())
                .GroupBy(a => a.QuestionId)
                .Select(g => g.Last())
                .ToList();

            // ---------- validation ----------
            var errors = new List<string>();
            foreach (var a in incoming)
            {
                if (!questions.TryGetValue(a.QuestionId, out var q))
                {
                    errors.Add($"Question {a.QuestionId} is not part of this evaluation");
                    continue;
                }
                if (q.QuestionType == EvalQuestionType.Rating && a.Score.HasValue && (a.Score < 1 || a.Score > cycle.RatingScale))
                    errors.Add($"Score of \"{q.Text}\" must be between 1 and {cycle.RatingScale}");
                if (a.Comment?.Length > 2000)
                    errors.Add($"Comment of \"{q.Text}\" is too long");
            }

            if (model.Submit)
            {
                var byId = incoming.ToDictionary(a => a.QuestionId);
                foreach (var q in questions.Values.Where(q => q.IsRequired))
                {
                    byId.TryGetValue(q.QuestionId, out var a);
                    bool missing = q.QuestionType == EvalQuestionType.Rating
                        ? a?.Score == null
                        : string.IsNullOrWhiteSpace(a?.Comment);
                    if (missing) errors.Add($"\"{q.Text}\" is required");
                }
            }

            if (errors.Count > 0)
                return ResponseDTO.ErrorData("Please review your answers", errors);

            // ---------- upsert answers ----------
            var existing = assignment.Answers.ToDictionary(a => a.QuestionId);
            foreach (var a in incoming)
            {
                var q = questions[a.QuestionId];
                int? score = q.QuestionType == EvalQuestionType.Rating ? a.Score : null;
                string? comment = string.IsNullOrWhiteSpace(a.Comment) ? null : a.Comment.Trim();

                if (existing.TryGetValue(a.QuestionId, out var entity))
                {
                    entity.Score = score;
                    entity.Comment = comment;
                    entity.UpdatedAt = DateTime.Now;
                    entity.UpdatedBy = userId;
                }
                else
                {
                    await _context.EvalAnswers.AddAsync(new EvalAnswerModel
                    {
                        AssignmentId = assignment.Id,
                        QuestionId = a.QuestionId,
                        Score = score,
                        Comment = comment,
                        CreatedAt = DateTime.Now,
                        CreatedBy = userId
                    });
                }
            }

            assignment.OverallComment = string.IsNullOrWhiteSpace(model.OverallComment) ? null : model.OverallComment.Trim();
            assignment.Status = model.Submit ? EvalAssignmentStatus.Submitted : EvalAssignmentStatus.Draft;
            assignment.SubmittedAt = model.Submit ? DateTime.Now : null;
            assignment.UpdatedAt = DateTime.Now;
            assignment.UpdatedBy = userId;

            await _context.SaveChangesAsync();
            await Evaluation360DataLoader.RefreshParticipantStatus(_context, assignment.ParticipantId);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(model.Submit ? "Evaluation submitted, thank you" : "Draft saved");
        }
        catch (Exception ex)
        {
            return ResponseDTO.Error(ex.Message);
        }
    }

    // =================================== Helpers ===================================

    private static bool IsOpen(EvalCycleModel cycle) =>
        cycle.Status == EvalCycleStatus.Active
        && DateTime.Today >= cycle.StartDate.Date
        && DateTime.Today <= cycle.EndDate.Date;

    private sealed class TemplateQuestionRow
    {
        public int QuestionId { get; set; }
        public int SortOrder { get; set; }
        public string Text { get; set; } = string.Empty;
        public string? TextAr { get; set; }
        public EvalQuestionType QuestionType { get; set; }
        public bool IsRequired { get; set; }
        public int CompetencyId { get; set; }
        public string CompetencyName { get; set; } = string.Empty;
        public string? CompetencyNameAr { get; set; }
        public string? CompetencyDescription { get; set; }
        public int CompetencySort { get; set; }
    }

    private Task<List<TemplateQuestionRow>> LoadTemplateQuestions(int templateId) =>
        _context.EvalTemplateQuestions
            .Where(t => t.TemplateId == templateId && t.Question!.IsActive)
            .Select(t => new TemplateQuestionRow
            {
                QuestionId = t.QuestionId,
                SortOrder = t.SortOrder,
                Text = t.Question!.Text,
                TextAr = t.Question.TextAr,
                QuestionType = t.Question.QuestionType,
                IsRequired = t.Question.IsRequired,
                CompetencyId = t.Question.CompetencyId,
                CompetencyName = t.Question.Competency!.Name,
                CompetencyNameAr = t.Question.Competency.NameAr,
                CompetencyDescription = t.Question.Competency.Description,
                CompetencySort = t.Question.Competency.SortOrder
            })
            .AsNoTracking()
            .ToListAsync();
}
