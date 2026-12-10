using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Performance;
using LoqaHR.Dtos.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Performance
{
    /// <summary>Performance summary of the manager's team (HR: the company) for a goal cycle.</summary>
    public interface IPerformanceDashboard
    {
        Task<ResponseDTO> Summary(int? cycleId, PerfCaller caller, string? departmentCode);
    }

    public class PerformanceDashboardService : IPerformanceDashboard
    {
        private readonly AppDbContext _db;
        private readonly IGoalService _goals;

        public PerformanceDashboardService(AppDbContext db, IGoalService goals)
        {
            _db = db;
            _goals = goals;
        }

        public async Task<ResponseDTO> Summary(int? cycleId, PerfCaller caller, string? departmentCode)
        {
            var users = _db.Users.Where(u => u.Status == LoqaHR.Access.Enum.UserStatus.Active);
            if (!caller.IsHr) users = users.Where(u => u.ParentId == caller.UserId);
            if (!string.IsNullOrWhiteSpace(departmentCode)) users = users.Where(u => u.DepartmentCode == departmentCode);
            var scope = users.Select(u => u.Id);

            var cycle = cycleId.HasValue
                ? await _db.GoalCycles.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cycleId)
                : await _db.GoalCycles.AsNoTracking().Where(c => c.Status >= GoalCycleStatus.Planning && c.Status < GoalCycleStatus.Closed)
                      .OrderByDescending(c => c.StartDate).FirstOrDefaultAsync();
            var since = DateTime.UtcNow.Date.AddDays(-30);
            var dto = new PerformanceSummaryDto
            {
                CycleId = cycle?.Id,
                CycleName = cycle?.Name,
                CycleStatus = cycle?.Status,
                Employees = await scope.CountAsync(),
                ActivePips = await _db.Pips.CountAsync(p => scope.Contains(p.UserId) && (p.Status == PipStatus.Active || p.Status == PipStatus.Extended)),
                IdpsPendingApproval = await _db.Idps.CountAsync(i => scope.Contains(i.UserId) && i.Status == IdpStatus.Submitted),
                ActiveIdps = await _db.Idps.CountAsync(i => scope.Contains(i.UserId) && i.Status == IdpStatus.Approved),
                CheckInsLast30Days = await _db.CheckIns.CountAsync(c => scope.Contains(c.UserId) && c.MeetingDate >= since),
            };
            if (cycle == null) return ResponseDTO.Succeeded(PerformanceCore.Ok, dto);

            var res = await _goals.TeamPlans(cycle.Id, caller, null, null, departmentCode);
            var plans = res.Data as List<GoalPlanDto> ?? new();
            dto.Plans = plans;
            dto.PlansDraft = plans.Count(p => p.Status is GoalPlanStatus.Draft or GoalPlanStatus.Returned);
            dto.PlansSubmitted = plans.Count(p => p.Status == GoalPlanStatus.Submitted);
            dto.PlansApproved = plans.Count(p => p.Status is GoalPlanStatus.Approved or GoalPlanStatus.SelfRated);
            dto.PlansRated = plans.Count(p => p.Status == GoalPlanStatus.Rated);
            var tracked = plans.Where(p => p.Status is GoalPlanStatus.Approved or GoalPlanStatus.SelfRated or GoalPlanStatus.Rated).ToList();
            dto.AverageProgress = tracked.Count == 0 ? null : decimal.Round(tracked.Average(p => p.OverallProgress), 1);
            var scored = plans.Where(p => p.FinalScore.HasValue).ToList();
            dto.AverageScore = scored.Count == 0 ? null : decimal.Round(scored.Average(p => p.FinalScore!.Value), 1);
            return ResponseDTO.Succeeded(PerformanceCore.Ok, dto);
        }
    }
}
