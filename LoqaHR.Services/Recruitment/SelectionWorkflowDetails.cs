using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

/// <summary>Hiring recommendations and job offers in the approvals inbox.</summary>
public class SelectionWorkflowDetails : IWorkflowRequestDetailsProvider
{
    private readonly RecruitmentCore _core;

    public SelectionWorkflowDetails(RecruitmentCore core) => _core = core;

    public bool Handles(string targetEntity) => targetEntity is SelectionRepo.WorkflowEntity or OfferRepo.WorkflowEntity;

    public Task<RequestDataDTO?> GetDetailsAsync(string targetEntity, int entityId) =>
        targetEntity == SelectionRepo.WorkflowEntity ? RecommendationAsync(entityId) : OfferAsync(entityId);

    private async Task<RequestDataDTO?> RecommendationAsync(int id)
    {
        var db = _core.Db;
        var r = await db.HiringRecommendations.IgnoreQueryFilters().Include(x => x.Backups).FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return null;
        var o = await db.JobOpenings.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == r.JobOpeningId);
        var appIds = r.Backups.Select(b => b.ApplicationId).Append(r.ApplicationId).ToList();
        var cands = await db.JobApplications.IgnoreQueryFilters().Where(a => appIds.Contains(a.Id))
            .Select(a => new { a.Id, a.Candidate!.FullName, a.Candidate.TotalExperienceYears }).ToListAsync();
        var sel = cands.FirstOrDefault(c => c.Id == r.ApplicationId);
        var score = await db.ApplicationScreenings.IgnoreQueryFilters().Where(s => s.ApplicationId == r.ApplicationId).Select(s => (decimal?)s.TotalScore).FirstOrDefaultAsync();
        var evals = await db.InterviewEvaluations.IgnoreQueryFilters()
            .Where(e => e.Interview!.ApplicationId == r.ApplicationId && e.Status == LoqaHR.Access.Enum.EvaluationStatus.Submitted && e.AverageScore != null)
            .Select(e => e.AverageScore!.Value).ToListAsync();
        var names = await _core.UserNamesAsync(new[] { r.CreatedBy });

        var lines = new List<string>
        {
            $"Recommendation {r.RecommendationNumber}",
            $"Job {o?.ReferenceNumber} - {o?.Title}",
            $"Selected candidate {sel?.FullName} ({sel?.TotalExperienceYears:0.#} years)",
        };
        if (score.HasValue) lines.Add($"Screening score {score:0.#}/100");
        if (evals.Count > 0) lines.Add($"Interview average {evals.Average():0.##}/5 ({evals.Count} evaluations)");
        if (r.ProposedSalary.HasValue) lines.Add($"Proposed salary {r.ProposedSalary:0.##}" + (r.IsAboveRange ? " (ABOVE THE RANGE)" : ""));
        if (r.ProposedJoiningDate.HasValue) lines.Add($"Joining {r.ProposedJoiningDate:yyyy-MM-dd}");
        if (r.Backups.Count > 0) lines.Add("Backups " + string.Join(", ", r.Backups.OrderBy(b => b.Rank).Select(b => cands.FirstOrDefault(c => c.Id == b.ApplicationId)?.FullName)));
        lines.Add("Justification " + r.Justification);
        if (!string.IsNullOrWhiteSpace(r.HrRecommendation)) lines.Add("HR " + r.HrRecommendation);
        if (!string.IsNullOrWhiteSpace(r.HiringManagerRecommendation)) lines.Add("Hiring manager " + r.HiringManagerRecommendation);
        return new RequestDataDTO
        {
            Status = r.Status.ToString(),
            TransDate = r.SubmittedAt ?? r.CreatedAt,
            RequestType = "Hiring recommendation",
            Title = $"Hiring recommendation {r.RecommendationNumber} - {sel?.FullName}",
            UserName = RecruitmentCore.Name(names, r.CreatedBy) ?? "",
            RequestInfo = string.Join(Environment.NewLine, lines)
        };
    }

    private async Task<RequestDataDTO?> OfferAsync(int versionId)
    {
        var db = _core.Db;
        var v = await db.JobOfferVersions.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == versionId);
        if (v == null) return null;
        var o = await db.JobOffers.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == v.OfferId);
        if (o == null) return null;
        var cand = await db.Candidates.IgnoreQueryFilters().Where(c => c.Id == o.CandidateId).Select(c => c.FullName).FirstOrDefaultAsync();
        var names = await _core.UserNamesAsync(new[] { v.CreatedBy });
        var lines = new List<string>
        {
            $"Offer {o.OfferNumber} version {v.VersionNo}",
            $"Candidate {cand}",
            $"Job title {v.JobTitle} - {v.DepartmentCode}",
            $"Basic {v.BasicSalary:0.##} + housing {v.HousingAllowance:0.##} + transport {v.TransportationAllowance:0.##} + other {v.OtherAllowances:0.##}",
            $"Gross monthly {v.GrossSalary:0.##}" + (v.IsAboveRange ? " (ABOVE THE RANGE)" : ""),
            $"Joining {v.JoiningDate:yyyy-MM-dd}, offer valid until {v.ExpiryDate:yyyy-MM-dd}",
        };
        if (v.ProbationMonths.HasValue) lines.Add($"Probation {v.ProbationMonths} months");
        if (v.CandidateRequestedSalary.HasValue) lines.Add($"Candidate asked {v.CandidateRequestedSalary:0.##}: {v.NegotiationNote}");
        if (!string.IsNullOrWhiteSpace(v.ChangeReason)) lines.Add("Change " + v.ChangeReason);
        return new RequestDataDTO
        {
            Status = v.Status.ToString(),
            TransDate = v.SubmittedAt ?? v.CreatedAt,
            RequestType = "Job offer",
            Title = $"Job offer {o.OfferNumber} v{v.VersionNo} - {cand}",
            UserName = RecruitmentCore.Name(names, v.CreatedBy) ?? "",
            RequestInfo = string.Join(Environment.NewLine, lines)
        };
    }
}
