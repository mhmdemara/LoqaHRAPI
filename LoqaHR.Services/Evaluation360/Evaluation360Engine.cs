using System;
using System.Collections.Generic;
using System.Linq;
using LoqaHR.Access.Enum;

namespace LoqaHR.Services.Evaluation360;

// =====================================================================================
//  Pure logic (no database) so it can be unit tested:
//   - Evaluation360AssignmentGenerator : who rates whom, from the template rules
//   - Evaluation360Calculator          : weighted scores per group / competency / final
// =====================================================================================

public class EvalEmployeeInfo
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? JobName { get; set; }
    public string? DepartmentCode { get; set; }
    public string? BusinessUnitCode { get; set; }
    public int? TeamId { get; set; }
    public int? ParentId { get; set; }
}

public class EvalRuleInfo
{
    public EvalRaterType RaterType { get; set; }
    public decimal Weight { get; set; }
    public int MinRaters { get; set; }
    public int MaxRaters { get; set; }
    public EvalPeerScope? PeerScope { get; set; }
    public List<string> RaterJobNames { get; set; } = new();
}

public class EvalGeneratedAssignment
{
    public int RaterId { get; set; }
    public EvalRaterType RaterType { get; set; }
}

public static class Evaluation360AssignmentGenerator
{
    // Higher priority wins when the same person matches more than one rule.
    private static readonly EvalRaterType[] Priority =
    {
        EvalRaterType.Self,
        EvalRaterType.Manager,
        EvalRaterType.SecondLevelManager,
        EvalRaterType.Subordinate,
        EvalRaterType.Peer
    };

    public static List<EvalGeneratedAssignment> Generate(
        EvalEmployeeInfo target,
        IReadOnlyCollection<EvalEmployeeInfo> employees,
        IReadOnlyCollection<EvalRuleInfo> rules,
        Random random,
        List<string> warnings)
    {
        var result = new List<EvalGeneratedAssignment>();
        var used = new HashSet<int>();
        var byId = employees.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());

        foreach (var type in Priority)
        {
            var rule = rules.FirstOrDefault(r => r.RaterType == type);
            if (rule == null) continue;

            var candidates = new List<EvalEmployeeInfo>();
            switch (type)
            {
                case EvalRaterType.Self:
                    candidates.Add(target);
                    break;

                case EvalRaterType.Manager:
                    if (target.ParentId.HasValue && byId.TryGetValue(target.ParentId.Value, out var manager))
                        candidates.Add(manager);
                    break;

                case EvalRaterType.SecondLevelManager:
                    if (target.ParentId.HasValue && byId.TryGetValue(target.ParentId.Value, out var m1)
                        && m1.ParentId.HasValue && byId.TryGetValue(m1.ParentId.Value, out var m2))
                        candidates.Add(m2);
                    break;

                case EvalRaterType.Subordinate:
                    candidates.AddRange(employees.Where(e => e.ParentId == target.Id && e.Id != target.Id));
                    break;

                case EvalRaterType.Peer:
                    candidates.AddRange(employees.Where(e => IsPeer(target, e, rule)));
                    break;
            }

            candidates = candidates.Where(c => !used.Contains(c.Id)).ToList();

            if (rule.MaxRaters > 0 && candidates.Count > rule.MaxRaters)
                candidates = candidates.OrderBy(_ => random.Next()).Take(rule.MaxRaters).ToList();

            if (candidates.Count < rule.MinRaters)
                warnings.Add($"{target.Name}: {type} raters found {candidates.Count} of minimum {rule.MinRaters}");

            foreach (var c in candidates)
            {
                used.Add(c.Id);
                result.Add(new EvalGeneratedAssignment { RaterId = c.Id, RaterType = type });
            }
        }

        return result;
    }

    public static bool IsPeer(EvalEmployeeInfo target, EvalEmployeeInfo other, EvalRuleInfo rule)
    {
        if (other.Id == target.Id) return false;
        if (target.ParentId == other.Id) return false;   // own manager
        if (other.ParentId == target.Id) return false;   // own subordinate

        var jobs = rule.RaterJobNames.Where(j => !string.IsNullOrWhiteSpace(j)).Select(j => j.Trim()).ToList();
        bool jobMatch = jobs.Count == 0
            ? SameText(other.JobName, target.JobName)
            : jobs.Any(j => SameText(j, other.JobName));
        if (!jobMatch) return false;

        return (rule.PeerScope ?? EvalPeerScope.SameDepartment) switch
        {
            EvalPeerScope.SameDepartment => SameText(other.DepartmentCode, target.DepartmentCode),
            EvalPeerScope.SameTeam => target.TeamId.HasValue && other.TeamId == target.TeamId,
            EvalPeerScope.SameBusinessUnit => SameText(other.BusinessUnitCode, target.BusinessUnitCode),
            _ => true
        };
    }

    private static bool SameText(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b)
        && string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);
}

// ------------------------------------ Calculator ------------------------------------

public class EvalScoreAnswer
{
    public int QuestionId { get; set; }
    public int CompetencyId { get; set; }
    public int? Score { get; set; }
}

public class EvalScoreResponse
{
    public int AssignmentId { get; set; }
    public EvalRaterType RaterType { get; set; }
    public List<EvalScoreAnswer> Answers { get; set; } = new();
}

public class EvalGroupResult
{
    public EvalRaterType RaterType { get; set; }
    public decimal Weight { get; set; }
    public int Responses { get; set; }
    public decimal? Average { get; set; }
}

public class EvalCalculationResult
{
    public List<EvalGroupResult> Groups { get; set; } = new();

    /// <summary>Weighted average on the rating scale.</summary>
    public decimal? FinalOnScale { get; set; }

    /// <summary>Weighted average as percentage of the rating scale (0-100).</summary>
    public decimal? FinalPercent { get; set; }
}

public static class Evaluation360Calculator
{
    /// <summary>
    /// 1) Each rater's average = mean of his rating answers (optionally filtered).
    /// 2) Group average     = mean of the raters' averages in that group (each rater counts once).
    /// 3) Final             = sum(weight * groupAvg) / sum(weight) for groups that have responses,
    ///                        so a missing group does not pull the score down.
    /// </summary>
    public static EvalCalculationResult Calculate(
        IEnumerable<EvalScoreResponse> responses,
        IDictionary<EvalRaterType, decimal> weights,
        int ratingScale,
        Func<EvalScoreAnswer, bool>? answerFilter = null)
    {
        var result = new EvalCalculationResult();
        var list = responses.ToList();

        foreach (var group in list.GroupBy(r => r.RaterType))
        {
            var raterAverages = group
                .Select(r => RaterAverage(r, answerFilter))
                .Where(a => a.HasValue)
                .Select(a => a!.Value)
                .ToList();

            weights.TryGetValue(group.Key, out var w);
            result.Groups.Add(new EvalGroupResult
            {
                RaterType = group.Key,
                Weight = w,
                Responses = raterAverages.Count,
                Average = raterAverages.Count == 0 ? null : Round(raterAverages.Average())
            });
        }

        var scored = result.Groups.Where(g => g.Average.HasValue && g.Weight > 0).ToList();
        decimal totalWeight = scored.Sum(g => g.Weight);
        if (totalWeight > 0)
        {
            result.FinalOnScale = Round(scored.Sum(g => g.Weight * g.Average!.Value) / totalWeight);
            result.FinalPercent = ToPercent(result.FinalOnScale, ratingScale);
        }

        result.Groups = result.Groups.OrderBy(g => (int)g.RaterType).ToList();
        return result;
    }

    public static decimal? RaterAverage(EvalScoreResponse response, Func<EvalScoreAnswer, bool>? filter = null)
    {
        var scores = response.Answers
            .Where(a => a.Score.HasValue && (filter == null || filter(a)))
            .Select(a => (decimal)a.Score!.Value)
            .ToList();
        return scores.Count == 0 ? null : scores.Average();
    }

    public static decimal? ToPercent(decimal? valueOnScale, int ratingScale)
    {
        if (!valueOnScale.HasValue || ratingScale <= 0) return null;
        return Round(valueOnScale.Value / ratingScale * 100m);
    }

    public static decimal? Mean(IEnumerable<decimal?> values)
    {
        var v = values.Where(x => x.HasValue).Select(x => x!.Value).ToList();
        return v.Count == 0 ? null : Round(v.Average());
    }

    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Final score with the goals: 360 × (100 − w)% + goals × w%. Without one of them the other one alone.
    /// </summary>
    public static decimal? WithGoals(decimal? evaluation, decimal? goals, decimal goalsWeight)
    {
        if (goalsWeight <= 0 || goals == null) return evaluation;
        if (evaluation == null) return Round(goals.Value);
        var w = Math.Clamp(goalsWeight, 0, 100) / 100m;
        return Round(evaluation.Value * (1 - w) + goals.Value * w);
    }
}
