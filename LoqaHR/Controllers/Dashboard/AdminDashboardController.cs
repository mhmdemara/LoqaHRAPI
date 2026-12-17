using System.Linq.Expressions;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.WorkFlow;
using LoqaHR.Access.Tenant.Models;
using LoqaHR.Dtos.Dashboard;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LoqaHRAPI.Controllers
{
    /// <summary>
    /// LoqaHR dashboards - one call per dashboard.
    ///
    /// GET api/v1/dashboard/company?from=2026-11-01&to=2026-11-30   (admin, hr)   current company only
    /// GET api/v1/dashboard/platform?from=...&to=...                  (superadmin)  all companies
    ///
    /// "from"/"to" are optional (default: current month). Trends always cover the last 12 months
    /// (attendance: last 30 days). Company data is scoped by the existing tenant query filters;
    /// the platform endpoint uses IgnoreQueryFilters() to read across companies.
    /// Built against the models in LoqaHR.Access - see backend/dashboard/README_AR.md.
    /// </summary>
    [ApiController]
    [Route("api/v1/dashboard")]
    public class AdminDashboardController : ControllerBase
    {
        private readonly AppDbContext _db;

        public AdminDashboardController(AppDbContext db) => _db = db;

        // ===================================================================== company
        [HttpGet("company")]
        [Authorize(Roles = "admin,hr")]
        public async Task<IActionResult> Company([FromQuery] DateTime? from, [FromQuery] DateTime? to)
        {
            var (start, end) = Range(from, to);           // end is exclusive
            var span = end - start;
            var prevStart = start - span;
            var today = DateTime.Today;                   // CHECK: server timezone = company timezone (KSA)
            var tomorrow = today.AddDays(1);
            var yearStart = new DateTime(today.Year, today.Month, 1).AddMonths(-11);

            var dto = new CompanyDashboardDto
            {
                Period = new PeriodDto { From = start, To = end.AddDays(-1) },
                GeneratedAt = DateTime.UtcNow,
            };

            // ------------------------------------------------------------ workforce
            var users = _db.Users.AsNoTracking();
            var active = users.Where(u => u.Status == UserStatus.Active);
            var activeCount = await active.CountAsync();
            var joiners = await users.CountAsync(u => (u.DateOfJoining ?? u.CreatedAt) >= start && (u.DateOfJoining ?? u.CreatedAt) < end);
            var leavers = await _db.ResignationRequest.AsNoTracking()
                .CountAsync(r => r.Status == RequestStatus.Approved && r.LastWorkingDate >= start && r.LastWorkingDate < end);
            var activeAtStart = Math.Max(activeCount - joiners + leavers, 0);
            var avgHeadcount = (activeAtStart + activeCount) / 2m;

            dto.Workforce = new WorkforceKpis
            {
                ActiveEmployees = activeCount,
                Joiners = joiners,
                Leavers = leavers,
                TurnoverRate = avgHeadcount > 0 ? Math.Round(leavers / avgHeadcount * 100, 1) : 0,
                ActiveEmployeesPrevious = activeAtStart,
            };

            // ------------------------------------------------------------ today
            var att = _db.Attendances.AsNoTracking().Where(a => a.CheckInTime >= today && a.CheckInTime < tomorrow);
            var present = await att.Select(a => a.EmployeeId).Distinct().CountAsync();
            var checkedOut = await att.Where(a => a.Status != AttendanceStatus.CheckedIn).Select(a => a.EmployeeId).Distinct().CountAsync();
            var onLeave = await _db.LeaveRequests.AsNoTracking()
                .Where(l => l.Status == RequestStatus.Approved && l.IsCanceled != true && l.FromDate < tomorrow && l.ToDate >= today)
                .Select(l => l.UserId).Distinct().CountAsync();
            var onPermission = await _db.PermissionRequest.AsNoTracking()
                .Where(p => p.Status == RequestStatus.Approved && p.TransDate >= today && p.TransDate < tomorrow)
                .Select(p => p.UserId).Distinct().CountAsync();

            dto.Today = new TodayKpis
            {
                Date = today,
                IsHoliday = await _db.Holidays.AsNoTracking().AnyAsync(h => h.Date >= today && h.Date < tomorrow),
                Present = present,
                CheckedOut = checkedOut,
                OnLeave = onLeave,
                OnPermission = onPermission,
                NotCheckedIn = Math.Max(activeCount - present - onLeave, 0),
            };

            // ------------------------------------------------------------ approvals (workflow engine)
            var pendingSteps = _db.WorkflowStepInstances.AsNoTracking().Where(s => s.Status == WorkflowState.PendingApproval);
            var pendingCount = await pendingSteps.CountAsync();
            var oldest = pendingCount > 0 ? await pendingSteps.MinAsync(s => s.CreatedAt) : (DateTime?)null;
            var threeDaysAgo = DateTime.Now.AddDays(-3);

            dto.Approvals = new ApprovalKpis
            {
                Pending = pendingCount,
                PendingOverThreeDays = await pendingSteps.CountAsync(s => s.CreatedAt < threeDaysAgo),
                OldestPendingDays = oldest.HasValue ? Math.Round((decimal)(DateTime.Now - oldest.Value).TotalDays, 1) : 0,
                PendingByType = await pendingSteps
                    // Key = the request type (TargetEntity) so the dashboard can open the pending list filtered on it
                    .GroupBy(s => new { s.WorkflowInstance.WorkflowType.TargetEntity, s.WorkflowInstance.WorkflowType.Name })
                    .Select(g => new NamedValue { Key = g.Key.TargetEntity, Label = g.Key.Name, Value = g.Count() })
                    .OrderByDescending(x => x.Value)
                    .ToListAsync(),
            };

            // ------------------------------------------------------------ requests by type (period)
            dto.Requests = new List<RequestTypeStats>
            {
                await StatusStats("leave", _db.LeaveRequests, start, end, x => x.Status),
                await StatusStats("permission", _db.PermissionRequest, start, end, x => x.Status),
                await StatusStats("travel", _db.TravelRequest, start, end, x => x.Status),
                await StatusStats("training", _db.TrainingRequest, start, end, x => x.Status),
                await StatusStats("loan", _db.LoanRequests, start, end, x => x.Status),
                await StatusStats("expense", _db.ExpenseRequests, start, end, x => x.Status),
                await StatusStats("resignation", _db.ResignationRequest, start, end, x => x.Status),
                await DocumentStats(start, end),
                await CountOnly("exitVisa", _db.MZYExitVisa, start, end),
                await CountOnly("clearance", _db.MZYClearance, start, end),
                await CountOnly("salaryCertificate", _db.SalaryCertificate, start, end),
            };
            var decided = dto.Requests.Where(r => r.HasStatus).Sum(r => r.Approved + r.Rejected);
            dto.Approvals.ApprovalRate = decided > 0
                ? Math.Round(dto.Requests.Where(r => r.HasStatus).Sum(r => r.Approved) * 100m / decided, 1)
                : 0;

            // ------------------------------------------------------------ 12-month trend
            var trend = Months(yearStart, 12);
            await AddMonthly(trend, "leave", _db.LeaveRequests, yearStart);
            await AddMonthly(trend, "permission", _db.PermissionRequest, yearStart);
            await AddMonthly(trend, "travel", _db.TravelRequest, yearStart);
            await AddMonthly(trend, "training", _db.TrainingRequest, yearStart);
            await AddMonthly(trend, "loan", _db.LoanRequests, yearStart);
            await AddMonthly(trend, "expense", _db.ExpenseRequests, yearStart);
            dto.RequestsTrend = trend;

            // ------------------------------------------------------------ attendance trend (30 days)
            var attStart = today.AddDays(-29);
            var daily = await _db.Attendances.AsNoTracking()
                .Where(a => a.CheckInTime >= attStart && a.CheckInTime < tomorrow)
                .GroupBy(a => a.CheckInTime.Date)
                .Select(g => new { Day = g.Key, Present = g.Select(a => a.EmployeeId).Distinct().Count() })
                .ToListAsync();
            dto.AttendanceTrend = Enumerable.Range(0, 30).Select(i =>
            {
                var d = attStart.AddDays(i);
                var p = daily.FirstOrDefault(x => x.Day == d)?.Present ?? 0;
                return new SeriesPoint { Period = d.ToString("yyyy-MM-dd"), Values = { ["present"] = p } };
            }).ToList();

            // ------------------------------------------------------------ leave
            var approvedLeave = _db.LeaveRequests.AsNoTracking().Where(l => l.Status == RequestStatus.Approved && l.IsCanceled != true);
            dto.LeaveDaysByType = await approvedLeave
                .Where(l => l.FromDate < end && l.ToDate >= start)
                // TotalDays is computed in C# (not a column): use the deducted days that are stored
                .GroupBy(l => new { l.LeaveTypeId, l.LeaveType.Name })
                .Select(g => new NamedValue { Key = g.Key.LeaveTypeId.ToString(), Label = g.Key.Name, Value = g.Sum(l => l.NewDeductedDays ?? l.DeductedDays) })
                .OrderByDescending(x => x.Value)
                .ToListAsync();
            var inTwoWeeks = today.AddDays(14);
            dto.UpcomingLeaves = await approvedLeave
                .Where(l => l.FromDate >= today && l.FromDate < inTwoWeeks)
                .OrderBy(l => l.FromDate)
                .Take(8)
                .Select(l => new UpcomingLeave
                {
                    UserId = l.UserId,
                    // EmplyeeName and TotalDays are computed properties: build them from columns
                    EmployeeName = l.User.FirstName + " " + l.User.LastName,
                    LeaveType = l.LeaveType.Name,
                    From = l.FromDate,
                    To = l.ToDate,
                    Days = l.NewDeductedDays ?? l.DeductedDays,
                })
                .ToListAsync();

            // ------------------------------------------------------------ people
            dto.HeadcountByTeam = await active
                .GroupBy(u => u.Team != null ? u.Team.Name : null)
                .Select(g => new NamedValue { Key = g.Key ?? "none", Label = g.Key, Value = g.Count() })
                .OrderByDescending(x => x.Value)
                .ToListAsync();
            dto.HeadcountByGender = await active
                .GroupBy(u => u.Gender)
                .Select(g => new NamedValue { Key = g.Key.ToString(), Label = g.Key.ToString(), Value = g.Count() })
                .ToListAsync();

            // ------------------------------------------------------------ recruitment
            var openJobs = _db.JobOpenings.AsNoTracking().Where(j => j.Status == JobOpeningStatus.Published);
            var apps = _db.JobApplications.AsNoTracking().Where(a => a.AppliedAt >= start && a.AppliedAt < end);
            dto.Recruitment = new RecruitmentKpis
            {
                OpenJobs = await openJobs.CountAsync(),
                OpenVacancies = await openJobs.SumAsync(j => (int?)(j.Vacancies - j.HiredCount)) ?? 0,
                Applications = await apps.CountAsync(),
                Hires = await _db.JobApplications.AsNoTracking()
                    .CountAsync(a => a.Stage == ApplicationStage.Hired && a.StageChangedAt >= start && a.StageChangedAt < end),
                ByStage = (await apps.GroupBy(a => a.Stage).Select(g => new { g.Key, C = g.Count() }).ToListAsync())
                    .OrderBy(x => (int)x.Key)
                    .Select(x => new NamedValue { Key = x.Key.ToString(), Label = x.Key.ToString(), Value = x.C })
                    .ToList(),
                BySource = (await apps.GroupBy(a => a.Source).Select(g => new { g.Key, C = g.Count() }).ToListAsync())
                    .OrderByDescending(x => x.C)
                    .Select(x => new NamedValue { Key = x.Key.ToString(), Label = x.Key.ToString(), Value = x.C })
                    .ToList(),
            };

            // ------------------------------------------------------------ evaluation (current or latest cycle)
            var cycle = await _db.EvalCycles.AsNoTracking()
                .Where(c => c.Status != EvalCycleStatus.Draft && c.Status != EvalCycleStatus.Cancelled)
                .OrderBy(c => c.Status == EvalCycleStatus.Active ? 0 : 1)
                .ThenByDescending(c => c.StartDate)
                .FirstOrDefaultAsync();
            dto.Evaluation = new EvaluationKpis();
            if (cycle != null)
            {
                var assignments = _db.EvalAssignments.AsNoTracking().Where(a => a.Participant.CycleId == cycle.Id);
                var total = await assignments.CountAsync();
                var submitted = await assignments.CountAsync(a => a.Status == EvalAssignmentStatus.Submitted);
                dto.Evaluation = new EvaluationKpis
                {
                    CycleId = cycle.Id,
                    CycleName = cycle.Name,
                    CycleStatus = cycle.Status.ToString(),
                    EndDate = cycle.EndDate,
                    Participants = await _db.EvalParticipants.AsNoTracking().CountAsync(p => p.CycleId == cycle.Id),
                    AssignmentsTotal = total,
                    AssignmentsSubmitted = submitted,
                    CompletionRate = total > 0 ? Math.Round(submitted * 100m / total, 1) : 0,
                };
            }

            // ------------------------------------------------------------ money
            dto.Money = new MoneyKpis
            {
                LoansApproved = await _db.LoanRequests.AsNoTracking()
                    .Where(l => l.Status == RequestStatus.Approved && l.CreatedAt >= start && l.CreatedAt < end).SumAsync(l => (decimal?)l.Amount) ?? 0,
                ExpensesApproved = await _db.ExpenseRequests.AsNoTracking()
                    .Where(e => e.Status == RequestStatus.Approved && e.CreatedAt >= start && e.CreatedAt < end).SumAsync(e => (decimal?)e.Amount) ?? 0,
                ExpensesPending = await _db.ExpenseRequests.AsNoTracking()
                    .Where(e => e.Status == RequestStatus.Pending).SumAsync(e => (decimal?)e.Amount) ?? 0,
            };

            return Ok(new { isSuccess = true, message = "", data = dto });
        }

        // ==================================================================== platform
        [HttpGet("platform")]
        [Authorize(Roles = "superadmin")]
        public async Task<IActionResult> Platform([FromQuery] DateTime? from, [FromQuery] DateTime? to)
        {
            var (start, end) = Range(from, to);
            var prevStart = start - (end - start);
            var now = DateTime.UtcNow;
            var today = DateTime.Today;
            var yearStart = new DateTime(today.Year, today.Month, 1).AddMonths(-11);

            var tenants = _db.Tenants.AsNoTracking();
            var dto = new PlatformDashboardDto
            {
                Period = new PeriodDto { From = start, To = end.AddDays(-1) },
                GeneratedAt = now,
                Companies = await tenants.CountAsync(),
                ActiveCompanies = await tenants.CountAsync(t => t.SubscriptionStatus == SubscriptionStatusEnum.Active || t.SubscriptionStatus == SubscriptionStatusEnum.PaymentSuccess),
                TrialCompanies = await tenants.CountAsync(t => t.SubscriptionStatus == SubscriptionStatusEnum.OnBoarding),
                ExpiredCompanies = await tenants.CountAsync(t => t.SubscriptionStatus == SubscriptionStatusEnum.Expired),
                NewCompanies = await tenants.CountAsync(t => t.CreatedAt >= start && t.CreatedAt < end),
                NewCompaniesPrevious = await tenants.CountAsync(t => t.CreatedAt >= prevStart && t.CreatedAt < start),
            };

            // revenue = successful paid orders
            var paid = _db.Orders.AsNoTracking().IgnoreQueryFilters().Where(o => o.Status == OrderStatus.Success && o.Amount > 0);
            dto.Revenue = await paid.Where(o => o.CreatedAt >= start && o.CreatedAt < end).SumAsync(o => (decimal?)o.Amount) ?? 0;
            dto.RevenuePrevious = await paid.Where(o => o.CreatedAt >= prevStart && o.CreatedAt < start).SumAsync(o => (decimal?)o.Amount) ?? 0;

            // MRR: latest unexpired, non-promotional subscription per active company
            var liveSubs = await _db.TenantSubscriptions.AsNoTracking().IgnoreQueryFilters()
                .Where(s => s.EndDate >= now && !s.IsPromotional)
                .Select(s => new { s.TenantId, s.Plan.Price, s.Plan.Type, s.EndDate })
                .ToListAsync();
            dto.Mrr = Math.Round(liveSubs
                .GroupBy(s => s.TenantId)
                .Select(g => g.OrderByDescending(s => s.EndDate).First())
                .Sum(s => s.Type == PlanType.Yearly ? s.Price / 12m : s.Type == PlanType.Weekly ? s.Price * 52m / 12m : s.Price), 2);

            // trial conversion: companies created in the last 12 months that are now paying
            var cohort = tenants.Where(t => t.CreatedAt >= yearStart);
            var cohortCount = await cohort.CountAsync();
            var converted = await cohort.CountAsync(t => t.SubscriptionStatus == SubscriptionStatusEnum.Active || t.SubscriptionStatus == SubscriptionStatusEnum.PaymentSuccess);
            dto.TrialConversionRate = cohortCount > 0 ? Math.Round(converted * 100m / cohortCount, 1) : 0;

            // people across all companies
            var allUsers = _db.Users.AsNoTracking().IgnoreQueryFilters();
            dto.TotalEmployees = await allUsers.CountAsync(u => u.Status == UserStatus.Active && u.TenantId != null);
            var tomorrow = today.AddDays(1);
            dto.ActiveUsersToday = await _db.Attendances.AsNoTracking().IgnoreQueryFilters()
                .Where(a => a.CheckInTime >= today && a.CheckInTime < tomorrow).Select(a => a.EmployeeId).Distinct().CountAsync();

            // monthly signups + revenue
            var monthly = Months(yearStart, 12);
            var signups = await tenants.Where(t => t.CreatedAt >= yearStart)
                .GroupBy(t => new { t.CreatedAt.Year, t.CreatedAt.Month }).Select(g => new { g.Key.Year, g.Key.Month, C = g.Count() }).ToListAsync();
            var revenue = await paid.Where(o => o.CreatedAt >= yearStart)
                .GroupBy(o => new { o.CreatedAt.Year, o.CreatedAt.Month }).Select(g => new { g.Key.Year, g.Key.Month, S = g.Sum(o => o.Amount) }).ToListAsync();
            foreach (var p in monthly)
            {
                var y = int.Parse(p.Period[..4]); var m = int.Parse(p.Period[5..]);
                p.Values["signups"] = signups.FirstOrDefault(x => x.Year == y && x.Month == m)?.C ?? 0;
                p.Values["revenue"] = revenue.FirstOrDefault(x => x.Year == y && x.Month == m)?.S ?? 0;
            }
            dto.Monthly = monthly;

            dto.ByStatus = (await tenants.GroupBy(t => t.SubscriptionStatus).Select(g => new { g.Key, C = g.Count() }).ToListAsync())
                .OrderByDescending(x => x.C)
                .Select(x => new NamedValue { Key = x.Key.ToString(), Label = x.Key.ToString(), Value = x.C }).ToList();
            dto.ByPlan = await tenants
                .GroupBy(t => t.Plan != null ? t.Plan.Name : null)
                .Select(g => new NamedValue { Key = g.Key ?? "none", Label = g.Key, Value = g.Count() })
                .OrderByDescending(x => x.Value).ToListAsync();

            // tables
            var employeesByTenant = await allUsers.Where(u => u.Status == UserStatus.Active && u.TenantId != null)
                .GroupBy(u => u.TenantId!.Value).Select(g => new { TenantId = g.Key, C = g.Count() })
                .ToDictionaryAsync(x => x.TenantId, x => x.C);
            var subEnds = await _db.TenantSubscriptions.AsNoTracking().IgnoreQueryFilters()
                .GroupBy(s => s.TenantId).Select(g => new { TenantId = g.Key, End = g.Max(s => s.EndDate) })
                .ToDictionaryAsync(x => x.TenantId, x => x.End);

            CompanyRow Row(TenantModel t, string plan) => new()
            {
                TenantId = t.Id,
                Name = t.Name,
                Code = t.NormalizedName,
                Plan = plan,
                Status = t.SubscriptionStatus.ToString(),
                Employees = employeesByTenant.TryGetValue(t.Id, out var c) ? c : 0,
                CreatedAt = t.CreatedAt,
                SubscriptionEnds = subEnds.TryGetValue(t.Id, out var e) ? e : null,
            };

            var all = await tenants.Select(t => new { T = t, Plan = t.Plan != null ? t.Plan.Name : null }).ToListAsync();
            var in14 = now.AddDays(14);
            dto.TrialsEndingSoon = all
                .Where(x => x.T.SubscriptionStatus == SubscriptionStatusEnum.OnBoarding && subEnds.TryGetValue(x.T.Id, out var e) && e >= now && e <= in14)
                .Select(x => Row(x.T, x.Plan)).OrderBy(r => r.SubscriptionEnds).Take(10).ToList();
            dto.RecentSignups = all.OrderByDescending(x => x.T.CreatedAt).Take(8).Select(x => Row(x.T, x.Plan)).ToList();
            dto.TopCompanies = all.Select(x => Row(x.T, x.Plan)).OrderByDescending(r => r.Employees).Take(8).ToList();

            return Ok(new { isSuccess = true, message = "", data = dto });
        }

        // ===================================================================== helpers
        private static (DateTime start, DateTime end) Range(DateTime? from, DateTime? to)
        {
            var today = DateTime.Today;
            var start = (from ?? new DateTime(today.Year, today.Month, 1)).Date;
            var end = (to ?? start.AddMonths(1).AddDays(-1)).Date.AddDays(1); // exclusive
            if (end <= start) end = start.AddDays(1);
            if ((end - start).TotalDays > 366) start = end.AddDays(-366);
            return (start, end);
        }

        private static List<SeriesPoint> Months(DateTime first, int count) =>
            Enumerable.Range(0, count).Select(i => new SeriesPoint { Period = first.AddMonths(i).ToString("yyyy-MM") }).ToList();

        private static async Task<RequestTypeStats> StatusStats<T>(string type, IQueryable<T> set, DateTime start, DateTime end,
            Expression<Func<T, RequestStatus>> status) where T : BaseModel
        {
            var rows = await set.AsNoTracking().Where(x => x.CreatedAt >= start && x.CreatedAt < end)
                .GroupBy(status).Select(g => new { g.Key, C = g.Count() }).ToListAsync();
            int Of(RequestStatus s) => rows.FirstOrDefault(r => r.Key == s)?.C ?? 0;
            return new RequestTypeStats
            {
                Type = type,
                Total = rows.Sum(r => r.C),
                Pending = Of(RequestStatus.Pending),
                Approved = Of(RequestStatus.Approved),
                Rejected = Of(RequestStatus.Rejected),
                Cancelled = Of(RequestStatus.Cancelled),
            };
        }

        private async Task<RequestTypeStats> DocumentStats(DateTime start, DateTime end)
        {
            var rows = await _db.DocumentRequests.AsNoTracking().Where(x => x.CreatedAt >= start && x.CreatedAt < end)
                .GroupBy(x => x.Status).Select(g => new { g.Key, C = g.Count() }).ToListAsync();
            int Of(DocumentRequestStatus s) => rows.FirstOrDefault(r => r.Key == s)?.C ?? 0;
            return new RequestTypeStats
            {
                Type = "document",
                Total = rows.Sum(r => r.C),
                Pending = Of(DocumentRequestStatus.Pending),
                Approved = Of(DocumentRequestStatus.Approved),
                Rejected = Of(DocumentRequestStatus.Rejected),
            };
        }

        private static async Task<RequestTypeStats> CountOnly<T>(string type, IQueryable<T> set, DateTime start, DateTime end) where T : BaseModel =>
            new() { Type = type, HasStatus = false, Total = await set.AsNoTracking().CountAsync(x => x.CreatedAt >= start && x.CreatedAt < end) };

        private static async Task AddMonthly<T>(List<SeriesPoint> points, string key, IQueryable<T> set, DateTime first) where T : BaseModel
        {
            var rows = await set.AsNoTracking().Where(x => x.CreatedAt >= first)
                .GroupBy(x => new { x.CreatedAt.Year, x.CreatedAt.Month })
                .Select(g => new { g.Key.Year, g.Key.Month, C = g.Count() }).ToListAsync();
            foreach (var p in points)
            {
                var y = int.Parse(p.Period[..4]); var m = int.Parse(p.Period[5..]);
                p.Values[key] = rows.FirstOrDefault(r => r.Year == y && r.Month == m)?.C ?? 0;
            }
        }
    }
}