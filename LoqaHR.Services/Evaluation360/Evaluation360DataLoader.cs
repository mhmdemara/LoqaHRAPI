using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Evaluation360;

/// <summary>Shared queries used by the cycle (close/calculate) and report services.</summary>
internal static class Evaluation360DataLoader
{
    /// <summary>Submitted responses (rating answers only) grouped by participant.</summary>
    public static async Task<Dictionary<int, List<EvalScoreResponse>>> LoadSubmittedResponses(AppDbContext context, List<int> participantIds)
    {
        var rows = await context.EvalAnswers
            .Where(a => participantIds.Contains(a.Assignment!.ParticipantId)
                        && a.Assignment.Status == EvalAssignmentStatus.Submitted
                        && a.Question!.QuestionType == EvalQuestionType.Rating)
            .Select(a => new
            {
                a.AssignmentId,
                a.Assignment!.ParticipantId,
                a.Assignment.RaterType,
                a.QuestionId,
                a.Question!.CompetencyId,
                a.Score
            })
            .AsNoTracking()
            .ToListAsync();

        // Raters who submitted without any rating answer still count as a response
        var submitted = await context.EvalAssignments
            .Where(a => participantIds.Contains(a.ParticipantId) && a.Status == EvalAssignmentStatus.Submitted)
            .Select(a => new { a.Id, a.ParticipantId, a.RaterType })
            .AsNoTracking()
            .ToListAsync();

        var answersByAssignment = rows.ToLookup(r => r.AssignmentId);

        return submitted
            .GroupBy(s => s.ParticipantId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(s => new EvalScoreResponse
                {
                    AssignmentId = s.Id,
                    RaterType = s.RaterType,
                    Answers = answersByAssignment[s.Id].Select(r => new EvalScoreAnswer
                    {
                        QuestionId = r.QuestionId,
                        CompetencyId = r.CompetencyId,
                        Score = r.Score
                    }).ToList()
                }).ToList());
    }

    /// <summary>Recomputes participant status from his assignments (caller saves changes).</summary>
    public static async Task RefreshParticipantStatus(AppDbContext context, int participantId)
    {
        var participant = await context.EvalParticipants.FirstOrDefaultAsync(p => p.Id == participantId);
        if (participant == null) return;

        var statuses = await context.EvalAssignments
            .Where(a => a.ParticipantId == participantId)
            .Select(a => a.Status)
            .ToListAsync();

        participant.Status = statuses.Count > 0 && statuses.All(s => s == EvalAssignmentStatus.Submitted)
            ? EvalParticipantStatus.Completed
            : statuses.Any(s => s != EvalAssignmentStatus.Pending)
                ? EvalParticipantStatus.InProgress
                : EvalParticipantStatus.Pending;
        participant.UpdatedAt = System.DateTime.Now;
    }

    /// <summary>Weights per rater type for each template.</summary>
    public static async Task<Dictionary<int, Dictionary<EvalRaterType, decimal>>> LoadWeights(AppDbContext context, List<int> templateIds)
    {
        var rules = await context.EvalTemplateRaterRules
            .Where(r => templateIds.Contains(r.TemplateId))
            .Select(r => new { r.TemplateId, r.RaterType, r.Weight })
            .AsNoTracking()
            .ToListAsync();

        return rules
            .GroupBy(r => r.TemplateId)
            .ToDictionary(g => g.Key, g => g.GroupBy(x => x.RaterType).ToDictionary(x => x.Key, x => x.First().Weight));
    }
}
