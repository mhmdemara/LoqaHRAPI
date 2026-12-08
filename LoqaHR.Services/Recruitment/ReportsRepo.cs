using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

public interface IReportsRepo
{
    Task<ResponseDTO> Dashboard(int userId, ReportFilterDto f);
    Task<ResponseDTO> Rows(int userId, string kind, ReportFilterDto f);
}

/// <summary>
/// Section 18. Scope = openings the user can see (HR: all, recruiter: his, hiring manager: his jobs) + the filters.
/// Formulas (shown on the dashboard):
///  - Time to fill = requisition approval (or publishing when no requisition) -> offer accepted, hires completed in the period.
///  - Time to hire = application date -> offer accepted.
///  - Offer acceptance = accepted / (accepted + declined + expired) of offers answered in the period. Offers withdrawn by the company are excluded.
///  - SLA = days spent in each stage (from the stage history) against the target of the stage.
/// </summary>
public class ReportsRepo : IReportsRepo
{
    private readonly RecruitmentCore _core;
    private readonly RecruitmentMessaging _msg;
    private AppDbContext _db => _core.Db;

    public ReportsRepo(RecruitmentCore core, RecruitmentMessaging msg)
    {
        _core = core;
        _msg = msg;
    }

    public static readonly Dictionary<ApplicationStage, int> DefaultSla = new()
    {
        [ApplicationStage.New] = 3, [ApplicationStage.CvScreening] = 3, [ApplicationStage.UnderReview] = 5, [ApplicationStage.Shortlisted] = 5,
        [ApplicationStage.HrInterview] = 7, [ApplicationStage.TechnicalInterview] = 7, [ApplicationStage.Assessment] = 7, [ApplicationStage.FinalInterview] = 7,
        [ApplicationStage.Selected] = 5, [ApplicationStage.OfferPreparation] = 3, [ApplicationStage.OfferSent] = 7, [ApplicationStage.OfferAccepted] = 30,
    };

    private int Target(ApplicationStage s) =>
        _msg.Settings.SlaDays.TryGetValue(s.ToString(), out var d) && d > 0 ? d : DefaultSla.TryGetValue(s, out var x) ? x : 7;

    private sealed record Scope(RecruitmentScope User, List<int> OpeningIds, DateTime From, DateTime To);

    private async Task<Scope?> ScopeAsync(int userId, ReportFilterDto f)
    {
        var scope = await _core.ScopeAsync(userId);
        var q = _core.VisibleOpenings(scope);
        if (!scope.IsTeam && !await q.AnyAsync()) return null;
        if (f.BranchId.HasValue) q = q.Where(o => o.BranchId == f.BranchId);
        if (!string.IsNullOrWhiteSpace(f.DepartmentCode)) q = q.Where(o => o.DepartmentCode == f.DepartmentCode);
        if (f.JobOpeningId.HasValue) q = q.Where(o => o.Id == f.JobOpeningId);
        if (f.RecruiterId.HasValue) q = q.Where(o => o.RecruiterId == f.RecruiterId);
        var to = (f.To ?? DateTime.UtcNow).Date.AddDays(1);
        var from = (f.From ?? to.AddMonths(-12)).Date;
        return new Scope(scope, await q.Select(o => o.Id).ToListAsync(), from, to);
    }

    private static decimal? Avg(IEnumerable<double> values)
    {
        var l = values.ToList();
        return l.Count == 0 ? null : Math.Round((decimal)l.Average(), 1);
    }

    public async Task<ResponseDTO> Dashboard(int userId, ReportFilterDto f)
    {
        var s = await ScopeAsync(userId, f);
        if (s == null) return ResponseDTO.Error("No recruitment data for you");
        var ids = s.OpeningIds;
        var now = DateTime.UtcNow;
        var d = new RecruitmentDashboardDto();

        var openings = await _db.JobOpenings.Where(o => ids.Contains(o.Id)).ToListAsync();
        var open = openings.Where(o => o.Status is JobOpeningStatus.Published or JobOpeningStatus.OnHold or JobOpeningStatus.Approved).ToList();
        d.OpenOpenings = open.Count;
        d.OpenVacancies = open.Sum(o => Math.Max(o.Vacancies - o.HiredCount, 0));

        var reqQ = _db.JobRequisitions.Where(r => r.Status == RequisitionStatus.PendingApproval);
        if (!s.User.IsTeam) reqQ = reqQ.Where(r => r.HiringManagerId == userId || r.CreatedBy == userId);
        if (f.BranchId.HasValue) reqQ = reqQ.Where(r => r.BranchId == f.BranchId);
        if (!string.IsNullOrWhiteSpace(f.DepartmentCode)) reqQ = reqQ.Where(r => r.DepartmentCode == f.DepartmentCode);
        d.PendingRequisitions = await reqQ.CountAsync();

        var apps = await _db.JobApplications.Where(a => ids.Contains(a.JobOpeningId))
            .Select(a => new { a.Id, a.JobOpeningId, a.Stage, a.AppliedAt, a.StageChangedAt, a.Source }).ToListAsync();
        var periodApps = apps.Where(a => a.AppliedAt >= s.From && a.AppliedAt < s.To).ToList();
        d.ActiveApplications = apps.Count(a => !ApplicationStages.IsClosed(a.Stage));
        d.NewApplications = periodApps.Count;
        d.ApplicantsByStage = periodApps.GroupBy(a => a.Stage).OrderBy(g => g.Key).Select(g => new KeyCountDto { Key = g.Key.ToString(), Count = g.Count() }).ToList();

        var next = await _db.Interviews.Where(i => ids.Contains(i.JobOpeningId) && i.Status == InterviewStatus.Scheduled && i.ScheduledAt >= now)
            .OrderBy(i => i.ScheduledAt).Take(200).ToListAsync();
        d.UpcomingInterviews = next.Count(i => i.ScheduledAt <= now.AddDays(7));
        var nextApps = next.Take(8).Select(i => i.ApplicationId).ToList();
        var nextNames = await _db.JobApplications.Where(a => nextApps.Contains(a.Id)).Select(a => new { a.Id, a.Candidate!.FullName, a.JobOpening!.Title }).ToListAsync();
        d.NextInterviews = next.Take(8).Select(i => new InterviewListDto
        {
            Id = i.Id, ApplicationId = i.ApplicationId, JobOpeningId = i.JobOpeningId, Round = i.Round, Type = i.Type, Mode = i.Mode, Status = i.Status,
            ScheduledAt = DateTime.SpecifyKind(i.ScheduledAt, DateTimeKind.Utc), DurationMinutes = i.DurationMinutes,
            CandidateName = nextNames.FirstOrDefault(n => n.Id == i.ApplicationId)?.FullName, JobTitle = nextNames.FirstOrDefault(n => n.Id == i.ApplicationId)?.Title
        }).ToList();

        var offers = await _db.JobOffers.Where(o => ids.Contains(o.JobOpeningId)).Select(o => new { o.Id, o.ApplicationId, o.Status, o.CreatedAt, o.RespondedAt }).ToListAsync();
        d.OffersByStatus = offers.Where(o => o.CreatedAt >= s.From && o.CreatedAt < s.To).GroupBy(o => o.Status).OrderBy(g => g.Key)
            .Select(g => new KeyCountDto { Key = g.Key.ToString(), Count = g.Count() }).ToList();
        d.OffersPending = offers.Count(o => o.Status is OfferStatus.Sent or OfferStatus.Viewed or OfferStatus.Negotiation);
        var answered = offers.Where(o => o.RespondedAt >= s.From && o.RespondedAt < s.To && o.Status is OfferStatus.Accepted or OfferStatus.Rejected or OfferStatus.Expired).ToList();
        var expired = offers.Where(o => o.Status == OfferStatus.Expired && o.CreatedAt >= s.From && o.CreatedAt < s.To && o.RespondedAt == null).ToList();
        int decided = answered.Count + expired.Count;
        d.OfferAcceptanceRate = decided == 0 ? null : Math.Round(100m * answered.Count(o => o.Status == OfferStatus.Accepted) / decided, 1);

        var hires = await _db.HiringRecords.Where(h => ids.Contains(h.JobOpeningId) && h.Status == HiringStatus.Completed && h.CompletedAt >= s.From && h.CompletedAt < s.To).ToListAsync();
        d.Hires = hires.Count;
        d.IntegrationFailures = await _db.HiringRecords.CountAsync(h => ids.Contains(h.JobOpeningId) && h.Status == HiringStatus.Failed);
        var months = new List<KeyCountDto>();
        for (var m = new DateTime(s.From.Year, s.From.Month, 1); m < s.To; m = m.AddMonths(1))
            months.Add(new KeyCountDto { Key = m.ToString("yyyy-MM"), Count = hires.Count(h => h.CompletedAt!.Value.Year == m.Year && h.CompletedAt.Value.Month == m.Month) });
        d.HiresByMonth = months.TakeLast(24).ToList();

        // time to fill / hire
        var reqIds = hires.Where(h => h.RequisitionId.HasValue).Select(h => h.RequisitionId!.Value).ToList();
        var reqApproved = await _db.JobRequisitions.Where(r => reqIds.Contains(r.Id)).Select(r => new { r.Id, r.ApprovedAt }).ToListAsync();
        var fill = new List<double>();
        var hire = new List<double>();
        foreach (var h in hires)
        {
            var accepted = offers.FirstOrDefault(o => o.Id == h.OfferId)?.RespondedAt ?? h.CompletedAt!.Value;
            var o = openings.FirstOrDefault(x => x.Id == h.JobOpeningId);
            var start = reqApproved.FirstOrDefault(r => r.Id == h.RequisitionId)?.ApprovedAt ?? o?.PublishedAt ?? o?.CreatedAt;
            if (start.HasValue && accepted >= start) fill.Add((accepted - start.Value).TotalDays);
            var applied = apps.FirstOrDefault(a => a.Id == h.ApplicationId)?.AppliedAt;
            if (applied.HasValue && accepted >= applied) hire.Add((accepted - applied.Value).TotalDays);
        }
        d.AvgTimeToFillDays = Avg(fill);
        d.AvgTimeToHireDays = Avg(hire);

        // by department / branch
        var hiredByOpening = hires.GroupBy(h => h.JobOpeningId).ToDictionary(g => g.Key, g => g.Count());
        var appsByOpening = periodApps.GroupBy(a => a.JobOpeningId).ToDictionary(g => g.Key, g => g.Count());
        GroupStatsDto Group(string key, IEnumerable<LoqaHR.Access.Models.Recruitment.JobOpeningModel> list) => new()
        {
            Key = key, Openings = list.Count(), Vacancies = list.Sum(o => o.Vacancies),
            Applications = list.Sum(o => appsByOpening.TryGetValue(o.Id, out var n) ? n : 0), Hires = list.Sum(o => hiredByOpening.TryGetValue(o.Id, out var n) ? n : 0)
        };
        var live = openings.Where(o => o.Status != JobOpeningStatus.Cancelled).ToList();
        d.ByDepartment = live.GroupBy(o => o.DepartmentCode).Select(g => Group(g.Key, g)).OrderByDescending(g => g.Applications).ToList();
        var branchNames = await _core.BranchNamesAsync(live.Select(o => o.BranchId));
        d.ByBranch = live.GroupBy(o => o.BranchId).Select(g => Group(RecruitmentCore.Name(branchNames, g.Key) ?? "-", g)).OrderByDescending(g => g.Applications).ToList();

        // sources
        var periodIds = periodApps.Select(a => a.Id).ToList();
        var audits = await _db.RecruitmentAudit.Where(x => x.Entity == RecruitmentEntity.Application && periodIds.Contains(x.EntityId) && x.ToStatus != null)
            .Select(x => new { x.EntityId, x.FromStatus, x.ToStatus, x.CreatedAt }).ToListAsync();
        var reached = new HashSet<string>(new[] { "Shortlisted", "HrInterview", "TechnicalInterview", "Assessment", "FinalInterview", "Selected", "OfferPreparation", "OfferSent", "OfferAccepted", "Hired" });
        var shortlisted = audits.Where(x => reached.Contains(x.ToStatus!) || (x.FromStatus != null && reached.Contains(x.FromStatus))).Select(x => x.EntityId).Concat(periodApps.Where(a => reached.Contains(a.Stage.ToString())).Select(a => a.Id)).ToHashSet();
        var offered = offers.Select(o => o.ApplicationId).ToHashSet();
        d.Sources = periodApps.GroupBy(a => a.Source).Select(g =>
        {
            int n = g.Count(), sl = g.Count(a => shortlisted.Contains(a.Id)), hi = g.Count(a => a.Stage == ApplicationStage.Hired);
            return new SourceStatsDto
            {
                Source = g.Key, Applications = n, Shortlisted = sl, Offers = g.Count(a => offered.Contains(a.Id)), Hires = hi,
                ShortlistRate = n == 0 ? 0 : Math.Round(100m * sl / n, 1), HireRate = n == 0 ? 0 : Math.Round(100m * hi / n, 1)
            };
        }).OrderByDescending(x => x.Applications).ToList();

        // SLA (time in each stage)
        var spent = new Dictionary<ApplicationStage, List<double>>();
        var breaching = new Dictionary<ApplicationStage, int>();
        foreach (var a in periodApps)
        {
            var moves = audits.Where(x => x.EntityId == a.Id && Enum.TryParse<ApplicationStage>(x.ToStatus, out _)).OrderBy(x => x.CreatedAt).ToList();
            var stage = ApplicationStage.New;
            var since = a.AppliedAt;
            foreach (var mv in moves)
            {
                if (Enum.TryParse<ApplicationStage>(mv.FromStatus, out var fromStage)) stage = fromStage;
                if (stage != ApplicationStage.OnHold && !ApplicationStages.IsClosed(stage))
                    (spent.TryGetValue(stage, out var l) ? l : spent[stage] = new List<double>()).Add(Math.Max(0, (mv.CreatedAt - since).TotalDays));
                stage = Enum.Parse<ApplicationStage>(mv.ToStatus!);
                since = mv.CreatedAt;
            }
            if (!ApplicationStages.IsClosed(a.Stage) && a.Stage != ApplicationStage.OnHold && (now - a.StageChangedAt).TotalDays > Target(a.Stage))
                breaching[a.Stage] = (breaching.TryGetValue(a.Stage, out var b) ? b : 0) + 1;
        }
        d.Sla = DefaultSla.Keys.Select(st =>
        {
            var l = spent.TryGetValue(st, out var x) ? x : new List<double>();
            int target = Target(st);
            return new SlaStatsDto
            {
                Stage = st, TargetDays = target, Transitions = l.Count, AverageDays = l.Count == 0 ? 0 : Math.Round((decimal)l.Average(), 1),
                WithinTargetRate = l.Count == 0 ? 100 : Math.Round(100m * l.Count(v => v <= target) / l.Count, 1),
                BreachingNow = breaching.TryGetValue(st, out var b) ? b : 0
            };
        }).ToList();

        // onboarding
        var appIds = apps.Select(a => a.Id).ToList();
        var plans = await _db.OnboardingPlans.Include(p => p.Tasks).Where(p => appIds.Contains(p.ApplicationId) && p.Status == OnboardingPlanStatus.InProgress).ToListAsync();
        var tasks = plans.SelectMany(p => p.Tasks).Where(t => t.Status != OnboardingTaskStatus.Rejected).ToList();
        d.OnboardingProgress = tasks.Count == 0 ? null : Math.Round(100m * tasks.Count(t => t.Status == OnboardingTaskStatus.Completed) / tasks.Count, 1);
        d.OnboardingOverdueTasks = tasks.Count(t => t.Status != OnboardingTaskStatus.Completed && t.DueDate < now.Date);
        return ResponseDTO.Succeeded("Done", d);
    }

    // ------------------------------------------------------------------ export rows

    public async Task<ResponseDTO> Rows(int userId, string kind, ReportFilterDto f)
    {
        var s = await ScopeAsync(userId, f);
        if (s == null) return ResponseDTO.Error("No recruitment data for you");
        var ids = s.OpeningIds;
        var r = new ReportRowsDto { Kind = kind };
        string D(DateTime? x) => x?.ToString("yyyy-MM-dd") ?? "";
        void Add(params (string col, object? val)[] cells)
        {
            if (r.Columns.Count == 0) r.Columns = cells.Select(c => c.col).ToList();
            r.Rows.Add(cells.ToDictionary(c => c.col, c => c.val));
        }
        switch ((kind ?? "").ToLowerInvariant())
        {
            case "openings":
            {
                var list = await _db.JobOpenings.Where(o => ids.Contains(o.Id)).OrderByDescending(o => o.Id).ToListAsync();
                var counts = await _db.JobApplications.Where(a => ids.Contains(a.JobOpeningId)).GroupBy(a => a.JobOpeningId).Select(g => new { g.Key, N = g.Count() }).ToListAsync();
                var names = await _core.UserNamesAsync(list.SelectMany(o => new[] { o.RecruiterId, o.HiringManagerId }));
                foreach (var o in list)
                    Add(("Reference", o.ReferenceNumber), ("Title", o.Title), ("Department", o.DepartmentCode), ("Status", o.Status.ToString()), ("Vacancies", o.Vacancies),
                        ("Hired", o.HiredCount), ("Applications", counts.FirstOrDefault(c => c.Key == o.Id)?.N ?? 0), ("Recruiter", RecruitmentCore.Name(names, o.RecruiterId)),
                        ("HiringManager", RecruitmentCore.Name(names, o.HiringManagerId)), ("Published", D(o.PublishedAt)), ("CloseDate", D(o.CloseDate)),
                        ("DaysOpen", o.PublishedAt.HasValue ? (int)(DateTime.UtcNow - o.PublishedAt.Value).TotalDays : null));
                break;
            }
            case "applications":
            {
                var list = await _db.JobApplications.Where(a => ids.Contains(a.JobOpeningId) && a.AppliedAt >= s.From && a.AppliedAt < s.To)
                    .Select(a => new { a.ApplicationNumber, a.Candidate!.FullName, Job = a.JobOpening!.Title, a.JobOpening.DepartmentCode, a.Stage, a.Source, a.AppliedAt, a.StageChangedAt })
                    .OrderByDescending(a => a.AppliedAt).Take(5000).ToListAsync();
                foreach (var a in list)
                    Add(("Application", a.ApplicationNumber), ("Candidate", a.FullName), ("Job", a.Job), ("Department", a.DepartmentCode), ("Stage", a.Stage.ToString()),
                        ("Source", a.Source.ToString()), ("Applied", D(a.AppliedAt)), ("StageSince", D(a.StageChangedAt)), ("DaysInStage", (int)(DateTime.UtcNow - a.StageChangedAt).TotalDays));
                break;
            }
            case "interviews":
            {
                var list = await _db.Interviews.Where(i => ids.Contains(i.JobOpeningId) && i.ScheduledAt >= s.From && i.ScheduledAt < s.To.AddDays(60))
                    .Include(i => i.Evaluations).OrderBy(i => i.ScheduledAt).Take(5000).ToListAsync();
                var appIds = list.Select(i => i.ApplicationId).ToList();
                var names = await _db.JobApplications.Where(a => appIds.Contains(a.Id)).Select(a => new { a.Id, a.Candidate!.FullName, a.JobOpening!.Title }).ToListAsync();
                foreach (var i in list)
                {
                    var n = names.FirstOrDefault(x => x.Id == i.ApplicationId);
                    var sub = i.Evaluations.Where(e => e.Status == EvaluationStatus.Submitted && e.AverageScore.HasValue).ToList();
                    Add(("Date", i.ScheduledAt.ToString("yyyy-MM-dd HH:mm") + " UTC"), ("Candidate", n?.FullName), ("Job", n?.Title), ("Round", i.Round), ("Type", i.Type.ToString()),
                        ("Mode", i.Mode.ToString()), ("Status", i.Status.ToString()), ("Evaluations", sub.Count), ("Average", sub.Count == 0 ? null : Math.Round(sub.Average(e => e.AverageScore!.Value), 2)));
                }
                break;
            }
            case "offers":
            {
                var list = await _db.JobOffers.Include(o => o.Versions).Where(o => ids.Contains(o.JobOpeningId) && o.CreatedAt >= s.From && o.CreatedAt < s.To).OrderByDescending(o => o.Id).ToListAsync();
                var cands = list.Select(o => o.CandidateId).ToList();
                var names = await _db.Candidates.Where(c => cands.Contains(c.Id)).Select(c => new { c.Id, c.FullName }).ToListAsync();
                foreach (var o in list)
                {
                    var v = OfferRepo.Current(o);
                    Add(("Offer", o.OfferNumber), ("Candidate", names.FirstOrDefault(c => c.Id == o.CandidateId)?.FullName), ("Job", v?.JobTitle), ("Status", o.Status.ToString()),
                        ("Version", o.CurrentVersionNo), ("Gross", s.User.IsTeam ? v?.GrossSalary : null), ("AboveRange", v?.IsAboveRange == true ? "Yes" : "No"),
                        ("Sent", D(o.SentAt)), ("Answered", D(o.RespondedAt)), ("Joining", D(v?.JoiningDate)));
                }
                break;
            }
            case "hires":
            {
                var list = await _db.HiringRecords.Where(h => ids.Contains(h.JobOpeningId) && h.CreatedAt >= s.From.AddMonths(-3)).OrderByDescending(h => h.Id).ToListAsync();
                foreach (var h in list)
                    Add(("Hire", h.HireNumber), ("Name", h.FullName), ("Job", h.JobTitle), ("Department", h.DepartmentCode), ("Status", h.Status.ToString()),
                        ("EmployeeNumber", h.EmployeeNumber), ("Joining", D(h.JoiningDate)), ("ActualJoining", D(h.ActualJoiningDate)), ("Completed", D(h.CompletedAt)),
                        ("Gross", s.User.IsTeam ? h.BasicSalary + h.HousingAllowance + h.TransportationAllowance + h.OtherAllowances : null), ("Attempts", h.Attempts));
                break;
            }
            case "onboarding":
            {
                var appIds = await _db.JobApplications.Where(a => ids.Contains(a.JobOpeningId)).Select(a => a.Id).ToListAsync();
                var list = await _db.OnboardingPlans.Include(p => p.Tasks).Where(p => appIds.Contains(p.ApplicationId)).OrderByDescending(p => p.Id).ToListAsync();
                foreach (var p in list)
                {
                    var t = p.Tasks.Where(x => x.Status != OnboardingTaskStatus.Rejected).ToList();
                    Add(("Employee", p.EmployeeName), ("EmployeeNumber", p.EmployeeNumber), ("Job", p.JobTitle), ("Department", p.DepartmentCode), ("Status", p.Status.ToString()),
                        ("Joining", D(p.JoiningDate)), ("ActualJoining", D(p.ActualJoiningDate)), ("Tasks", t.Count), ("Done", t.Count(x => x.Status == OnboardingTaskStatus.Completed)),
                        ("Overdue", t.Count(x => x.Status != OnboardingTaskStatus.Completed && x.DueDate < DateTime.UtcNow.Date)));
                }
                break;
            }
            default:
                return ResponseDTO.Error("Unknown report");
        }
        return ResponseDTO.Succeeded("Done", r);
    }
}
