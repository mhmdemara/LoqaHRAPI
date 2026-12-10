using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Performance;
using LoqaHR.Dtos.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Performance
{
    /// <summary>
    /// Goals: HR runs goal cycles (Draft → Planning → InProgress → Review → Closed) and sets company and
    /// department goals; each employee has one plan per cycle with weighted individual goals (total 100),
    /// sends it to the manager for approval, updates progress, and at the end the employee rates himself and
    /// the manager rates every goal. The weighted manager ratings give the plan's final score (0..100),
    /// which a 360 cycle can include.
    /// </summary>
    public interface IGoalService
    {
        Task<ResponseDTO> Cycles(bool isHr);
        Task<ResponseDTO> SaveCycle(SaveGoalCycleDto dto, int userId);
        Task<ResponseDTO> SetCycleStatus(GoalCycleStatusDto dto, int userId);
        Task<ResponseDTO> DeleteCycle(int id);

        Task<ResponseDTO> OrgGoals(int cycleId, string? departmentCode);
        Task<ResponseDTO> SaveGoal(SaveGoalDto dto, PerfCaller caller);
        Task<ResponseDTO> DeleteGoal(int id, PerfCaller caller);

        Task<ResponseDTO> MyPlan(int? cycleId, PerfCaller caller);
        Task<ResponseDTO> Plan(int planId, PerfCaller caller);
        Task<ResponseDTO> PlanOf(int userId, int cycleId, PerfCaller caller);
        Task<ResponseDTO> TeamPlans(int cycleId, PerfCaller caller, string? search, GoalPlanStatus? status, string? departmentCode);

        Task<ResponseDTO> Submit(int planId, PerfCaller caller);
        Task<ResponseDTO> Decide(GoalPlanDecisionDto dto, PerfCaller caller);
        Task<ResponseDTO> UpdateProgress(GoalProgressDto dto, PerfCaller caller);
        Task<ResponseDTO> MidReview(MidReviewDto dto, PerfCaller caller);
        Task<ResponseDTO> SelfRate(RatePlanDto dto, PerfCaller caller);
        Task<ResponseDTO> Rate(RatePlanDto dto, PerfCaller caller);
    }

    public class GoalService : IGoalService
    {
        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;

        public GoalService(AppDbContext db, PerformanceCore core)
        {
            _db = db;
            _core = core;
        }

        // ================================================================== cycles

        public async Task<ResponseDTO> Cycles(bool isHr)
        {
            var q = _db.GoalCycles.AsNoTracking().AsQueryable();
            if (!isHr) q = q.Where(c => c.Status != GoalCycleStatus.Draft);
            var cycles = await q.OrderByDescending(c => c.StartDate).ToListAsync();
            var ids = cycles.Select(c => c.Id).ToList();
            var counts = await _db.GoalPlans.AsNoTracking().Where(p => ids.Contains(p.CycleId))
                .GroupBy(p => p.CycleId)
                .Select(g => new
                {
                    g.Key,
                    All = g.Count(),
                    Approved = g.Count(p => p.Status == GoalPlanStatus.Approved || p.Status == GoalPlanStatus.SelfRated || p.Status == GoalPlanStatus.Rated),
                    Rated = g.Count(p => p.Status == GoalPlanStatus.Rated),
                })
                .ToDictionaryAsync(x => x.Key);
            return ResponseDTO.Succeeded(PerformanceCore.Ok, cycles.Select(c =>
            {
                var dto = ToDto(c);
                if (counts.TryGetValue(c.Id, out var n)) { dto.PlansCount = n.All; dto.ApprovedCount = n.Approved; dto.RatedCount = n.Rated; }
                return dto;
            }).ToList());
        }

        private static GoalCycleDto ToDto(GoalCycleModel c) => new()
        {
            Id = c.Id, Name = c.Name, Description = c.Description, StartDate = c.StartDate, EndDate = c.EndDate,
            PlanningDeadline = c.PlanningDeadline, MidReviewDate = c.MidReviewDate, Status = c.Status,
            MinGoals = c.MinGoals, MaxGoals = c.MaxGoals, RatingScale = c.RatingScale,
        };

        public async Task<ResponseDTO> SaveCycle(SaveGoalCycleDto dto, int userId)
        {
            var errors = new List<string>();
            var name = PerformanceCore.Clean(dto.Name, 150);
            var start = PerformanceCore.Date(dto.StartDate);
            var end = PerformanceCore.Date(dto.EndDate);
            var deadline = PerformanceCore.Date(dto.PlanningDeadline);
            var mid = PerformanceCore.Date(dto.MidReviewDate);
            if (name == null) errors.Add("Name is required");
            if (start == null) errors.Add("Start date is required");
            if (end == null) errors.Add("End date is required");
            if (start.HasValue && end.HasValue && end <= start) errors.Add("The end date must be after the start date");
            if (deadline.HasValue && end.HasValue && deadline > end) errors.Add("The planning deadline must be inside the cycle");
            if (mid.HasValue && (mid < start || mid > end)) errors.Add("The mid-cycle review must be inside the cycle");
            if (dto.MinGoals is < 1 or > 20) errors.Add("Minimum goals must be 1 to 20");
            if (dto.MaxGoals < dto.MinGoals || dto.MaxGoals > 20) errors.Add("Maximum goals must be between the minimum and 20");
            if (dto.RatingScale is < 3 or > 10) errors.Add("The rating scale must be 3 to 10");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            GoalCycleModel c;
            if (dto.Id == 0)
            {
                c = new GoalCycleModel { Status = GoalCycleStatus.Draft, CreatedBy = userId };
                _db.GoalCycles.Add(c);
            }
            else
            {
                var found = await _db.GoalCycles.FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Cycle not found");
                if (found.Status == GoalCycleStatus.Closed) return ResponseDTO.Error("A closed cycle can't be edited");
                if (found.Status >= GoalCycleStatus.Review && found.RatingScale != dto.RatingScale)
                    return ResponseDTO.Error("The rating scale can't change once the review started");
                c = found;
            }
            c.Name = name!;
            c.Description = PerformanceCore.Clean(dto.Description, 1000);
            c.StartDate = start!.Value;
            c.EndDate = end!.Value;
            c.PlanningDeadline = deadline;
            c.MidReviewDate = mid;
            c.MinGoals = dto.MinGoals;
            c.MaxGoals = dto.MaxGoals;
            c.RatingScale = dto.RatingScale;
            c.UpdatedBy = userId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", c.Id);
        }

        public async Task<ResponseDTO> SetCycleStatus(GoalCycleStatusDto dto, int userId)
        {
            var c = await _db.GoalCycles.FirstOrDefaultAsync(x => x.Id == dto.Id);
            if (c == null) return ResponseDTO.Error("Cycle not found");
            // forward one step at a time, or back one step (reopen) before closing
            var step = (int)dto.Status - (int)c.Status;
            if (step is not (1 or -1) || c.Status == GoalCycleStatus.Closed)
                return ResponseDTO.Error($"The cycle is {c.Status}: it can't move to {dto.Status}");
            if (dto.Status == GoalCycleStatus.Planning && c.Status == GoalCycleStatus.Draft
                && await _db.GoalCycles.AnyAsync(x => x.Id != c.Id && x.Status >= GoalCycleStatus.Planning && x.Status < GoalCycleStatus.Closed && x.StartDate < c.EndDate && x.EndDate > c.StartDate))
                return ResponseDTO.Error("Another open cycle covers the same dates");
            c.Status = dto.Status;
            c.UpdatedBy = userId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> DeleteCycle(int id)
        {
            var c = await _db.GoalCycles.FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) return ResponseDTO.Error("Cycle not found");
            if (c.Status != GoalCycleStatus.Draft || await _db.GoalPlans.AnyAsync(p => p.CycleId == id))
                return ResponseDTO.Error("Only a draft cycle without plans can be deleted");
            _db.Goals.RemoveRange(await _db.Goals.Where(g => g.CycleId == id).ToListAsync());
            _db.GoalCycles.Remove(c);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================== company / department goals

        public async Task<ResponseDTO> OrgGoals(int cycleId, string? departmentCode)
        {
            var q = _db.Goals.AsNoTracking().Where(g => g.CycleId == cycleId && g.Level != GoalLevel.Individual);
            if (!string.IsNullOrWhiteSpace(departmentCode))
                q = q.Where(g => g.Level == GoalLevel.Company || g.DepartmentCode == departmentCode);
            var goals = await q.OrderBy(g => g.Level).ThenBy(g => g.DepartmentCode).ThenBy(g => g.Title).ToListAsync();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, await GoalDtosAsync(goals, withUpdates: false));
        }

        public async Task<ResponseDTO> SaveGoal(SaveGoalDto dto, PerfCaller caller)
        {
            var cycle = await _db.GoalCycles.FirstOrDefaultAsync(c => c.Id == dto.CycleId);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");
            if (cycle.Status == GoalCycleStatus.Closed) return ResponseDTO.Error("The cycle is closed");

            GoalModel? goal = null;
            if (dto.Id > 0)
            {
                goal = await _db.Goals.Include(g => g.Plan).FirstOrDefaultAsync(g => g.Id == dto.Id && g.CycleId == dto.CycleId);
                if (goal == null) return ResponseDTO.Error("Goal not found");
                if (goal.Level != dto.Level) return ResponseDTO.Error("The level of a goal can't change");
            }

            GoalPlanModel? plan = null;
            if (dto.Level != GoalLevel.Individual)
            {
                if (!caller.IsHr) return ResponseDTO.Error("Company and department goals are set by HR");
            }
            else
            {
                var ownerId = goal?.Plan?.UserId ?? dto.UserId ?? caller.UserId;
                if (!await _core.CanSeeAsync(caller, ownerId)) return ResponseDTO.Error("Employee not found");
                plan = goal?.Plan ?? await PlanForAsync(cycle, ownerId);
                var (canEdit, why) = await CanEditGoalsAsync(plan, cycle, caller);
                if (!canEdit) return ResponseDTO.Error(why!);
            }

            var errors = new List<string>();
            var title = PerformanceCore.Clean(dto.Title, 250);
            if (title == null) errors.Add("Title is required");
            if (dto.Level == GoalLevel.Department && string.IsNullOrWhiteSpace(dto.DepartmentCode)) errors.Add("Department is required");
            if (dto.Level == GoalLevel.Individual && (dto.Weight <= 0 || dto.Weight > 100)) errors.Add("The weight must be more than 0 and at most 100");
            if (dto.MeasureType is GoalMeasureType.Number or GoalMeasureType.Currency && dto.TargetValue == null) errors.Add("The target value is required");
            if (dto.MeasureType == GoalMeasureType.Percent && dto.TargetValue is < 0 or > 100) errors.Add("A percent target is 0 to 100");
            var due = PerformanceCore.Date(dto.DueDate);
            if (due.HasValue && (due < cycle.StartDate || due > cycle.EndDate)) errors.Add("The due date must be inside the cycle");
            if (dto.ParentGoalId.HasValue)
            {
                var parent = await _db.Goals.AsNoTracking().FirstOrDefaultAsync(g => g.Id == dto.ParentGoalId && g.CycleId == cycle.Id);
                if (parent == null || parent.Level == GoalLevel.Individual || parent.Level >= dto.Level)
                    errors.Add("A goal aligns to a company or department goal of a higher level in the same cycle");
            }
            if (plan != null)
            {
                var others = plan.Id == 0 ? 0 : await _db.Goals.CountAsync(g => g.PlanId == plan.Id && g.Id != dto.Id && g.Status != GoalStatus.Cancelled);
                if (others + 1 > cycle.MaxGoals) errors.Add($"At most {cycle.MaxGoals} goals in a plan");
            }
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            if (goal == null)
            {
                goal = new GoalModel { CycleId = cycle.Id, Level = dto.Level, CreatedBy = caller.UserId };
                if (plan != null) goal.Plan = plan;
                _db.Goals.Add(goal);
            }
            goal.Title = title!;
            goal.Description = PerformanceCore.Clean(dto.Description, 2000);
            goal.DepartmentCode = dto.Level == GoalLevel.Department ? PerformanceCore.Clean(dto.DepartmentCode, 50) : null;
            goal.ParentGoalId = dto.ParentGoalId;
            goal.MeasureType = dto.MeasureType;
            goal.StartValue = dto.MeasureType == GoalMeasureType.Milestone ? null : dto.StartValue;
            goal.TargetValue = dto.MeasureType == GoalMeasureType.Milestone ? null : dto.TargetValue;
            goal.Unit = PerformanceCore.Clean(dto.Unit, 30);
            goal.Weight = dto.Level == GoalLevel.Individual ? decimal.Round(dto.Weight, 2) : 0;
            goal.DueDate = due;
            if (goal.CurrentValue.HasValue) goal.Progress = ProgressOf(goal, goal.CurrentValue, goal.Progress);
            goal.UpdatedBy = caller.UserId;
            if (plan is { Status: GoalPlanStatus.Returned } && plan.UserId == caller.UserId) plan.Status = GoalPlanStatus.Draft;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", goal.Id);
        }

        public async Task<ResponseDTO> DeleteGoal(int id, PerfCaller caller)
        {
            var goal = await _db.Goals.Include(g => g.Plan).Include(g => g.Cycle).FirstOrDefaultAsync(g => g.Id == id);
            if (goal == null) return ResponseDTO.Error("Goal not found");
            if (goal.Level != GoalLevel.Individual)
            {
                if (!caller.IsHr) return ResponseDTO.Error("Company and department goals are set by HR");
                if (await _db.Goals.AnyAsync(g => g.ParentGoalId == id)) return ResponseDTO.Error("Goals are aligned to this goal: change them first");
            }
            else
            {
                if (!await _core.CanSeeAsync(caller, goal.Plan!.UserId)) return ResponseDTO.Error("Goal not found");
                var (canEdit, why) = await CanEditGoalsAsync(goal.Plan, goal.Cycle!, caller);
                if (!canEdit) return ResponseDTO.Error(why!);
                if (goal.Plan.Status is GoalPlanStatus.Approved && !await _core.CanManageAsync(caller, goal.Plan.UserId))
                    return ResponseDTO.Error("An approved goal is cancelled by the manager");
            }
            _db.Goals.Remove(goal);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        /// <summary>
        /// The employee edits his goals while the plan is a draft or returned (planning / in progress);
        /// the manager or HR edits until the plan is rated.
        /// </summary>
        private async Task<(bool, string?)> CanEditGoalsAsync(GoalPlanModel plan, GoalCycleModel cycle, PerfCaller caller)
        {
            if (cycle.Status is GoalCycleStatus.Draft or GoalCycleStatus.Closed) return (false, $"The cycle is {cycle.Status}");
            if (plan.Status == GoalPlanStatus.Rated) return (false, "The plan is already rated");
            if (await _core.CanManageAsync(caller, plan.UserId)) return (true, null);
            if (plan.UserId != caller.UserId) return (false, "Employee not found");
            if (cycle.Status is not (GoalCycleStatus.Planning or GoalCycleStatus.InProgress)) return (false, "Goals can't be changed in the review");
            if (plan.Status is not (GoalPlanStatus.Draft or GoalPlanStatus.Returned))
                return (false, "The plan is sent to the manager: ask him to return it to change the goals");
            return (true, null);
        }

        /// <summary>The plan of an employee in a cycle (new, unsaved when he has none).</summary>
        private async Task<GoalPlanModel> PlanForAsync(GoalCycleModel cycle, int userId)
        {
            var plan = await _db.GoalPlans.FirstOrDefaultAsync(p => p.CycleId == cycle.Id && p.UserId == userId);
            if (plan != null) return plan;
            plan = new GoalPlanModel { CycleId = cycle.Id, Cycle = cycle, UserId = userId, ManagerId = await _core.ManagerOfAsync(userId), Status = GoalPlanStatus.Draft };
            _db.GoalPlans.Add(plan);
            return plan;
        }

        // ================================================================== plans

        public async Task<ResponseDTO> MyPlan(int? cycleId, PerfCaller caller)
        {
            var cycle = cycleId.HasValue
                ? await _db.GoalCycles.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cycleId && c.Status != GoalCycleStatus.Draft)
                : await CurrentCycleAsync();
            if (cycle == null) return ResponseDTO.Succeeded("No goal cycle", null);
            return ResponseDTO.Succeeded(PerformanceCore.Ok, await PlanDtoAsync(cycle, caller.UserId, caller));
        }

        /// <summary>The open cycle (planning, in progress or review), latest first; else the last closed one.</summary>
        private async Task<GoalCycleModel?> CurrentCycleAsync() =>
            await _db.GoalCycles.AsNoTracking().Where(c => c.Status >= GoalCycleStatus.Planning && c.Status < GoalCycleStatus.Closed)
                .OrderByDescending(c => c.StartDate).FirstOrDefaultAsync()
            ?? await _db.GoalCycles.AsNoTracking().Where(c => c.Status == GoalCycleStatus.Closed).OrderByDescending(c => c.EndDate).FirstOrDefaultAsync();

        public async Task<ResponseDTO> Plan(int planId, PerfCaller caller)
        {
            var plan = await _db.GoalPlans.AsNoTracking().FirstOrDefaultAsync(p => p.Id == planId);
            if (plan == null || !await _core.CanSeeAsync(caller, plan.UserId)) return ResponseDTO.Error("Plan not found");
            var cycle = await _db.GoalCycles.AsNoTracking().FirstAsync(c => c.Id == plan.CycleId);
            return ResponseDTO.Succeeded(PerformanceCore.Ok, await PlanDtoAsync(cycle, plan.UserId, caller));
        }

        public async Task<ResponseDTO> PlanOf(int userId, int cycleId, PerfCaller caller)
        {
            if (!await _core.CanSeeAsync(caller, userId)) return ResponseDTO.Error("Employee not found");
            var cycle = await _db.GoalCycles.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cycleId);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");
            return ResponseDTO.Succeeded(PerformanceCore.Ok, await PlanDtoAsync(cycle, userId, caller));
        }

        private async Task<GoalPlanDto> PlanDtoAsync(GoalCycleModel cycle, int userId, PerfCaller caller)
        {
            var plan = await _db.GoalPlans.AsNoTracking().FirstOrDefaultAsync(p => p.CycleId == cycle.Id && p.UserId == userId)
                       ?? new GoalPlanModel { CycleId = cycle.Id, UserId = userId, ManagerId = await _core.ManagerOfAsync(userId), Status = GoalPlanStatus.Draft };
            var goals = plan.Id == 0 ? new List<GoalModel>() : await _db.Goals.AsNoTracking().Where(g => g.PlanId == plan.Id).OrderBy(g => g.Id).ToListAsync();
            var people = await _core.PeopleAsync(new int?[] { userId, plan.ManagerId });
            var dto = PlanSummary(plan, cycle, goals, people);
            dto.Goals = await GoalDtosAsync(goals, withUpdates: true);

            var manage = await _core.CanManageAsync(caller, userId);
            var mine = caller.UserId == userId;
            var editable = (await CanEditGoalsAsync(plan, cycle, caller)).Item1;
            dto.IsMine = mine;
            dto.CanEditGoals = editable;
            dto.CanSubmit = mine && cycle.Status is GoalCycleStatus.Planning or GoalCycleStatus.InProgress
                            && plan.Status is GoalPlanStatus.Draft or GoalPlanStatus.Returned && goals.Count > 0;
            dto.CanApprove = manage && plan.Status == GoalPlanStatus.Submitted;
            dto.CanUpdateProgress = (mine || manage) && cycle.Status is GoalCycleStatus.InProgress or GoalCycleStatus.Review
                                    && plan.Status is GoalPlanStatus.Approved or GoalPlanStatus.SelfRated;
            dto.CanMidReview = manage && cycle.Status == GoalCycleStatus.InProgress && plan.Status == GoalPlanStatus.Approved;
            dto.CanSelfRate = mine && cycle.Status == GoalCycleStatus.Review && plan.Status == GoalPlanStatus.Approved;
            dto.CanRate = manage && cycle.Status == GoalCycleStatus.Review && plan.Status is GoalPlanStatus.Approved or GoalPlanStatus.SelfRated;
            return dto;
        }

        private static GoalPlanDto PlanSummary(GoalPlanModel plan, GoalCycleModel cycle, List<GoalModel> goals, Dictionary<int, PerfPersonDto> people)
        {
            var active = goals.Where(g => g.Status != GoalStatus.Cancelled).ToList();
            var weight = active.Sum(g => g.Weight);
            return new GoalPlanDto
            {
                Id = plan.Id,
                CycleId = cycle.Id,
                CycleName = cycle.Name,
                CycleStatus = cycle.Status,
                RatingScale = cycle.RatingScale,
                MinGoals = cycle.MinGoals,
                MaxGoals = cycle.MaxGoals,
                Employee = PerformanceCore.Person(people, plan.UserId),
                ManagerName = PerformanceCore.Name(people, plan.ManagerId),
                Status = plan.Status,
                SubmittedAt = plan.SubmittedAt,
                ApprovedAt = plan.ApprovedAt,
                ReturnNote = plan.ReturnNote,
                MidReviewAt = plan.MidReviewAt,
                MidReviewNote = plan.MidReviewNote,
                SelfRatedAt = plan.SelfRatedAt,
                RatedAt = plan.RatedAt,
                ManagerSummary = plan.ManagerSummary,
                FinalScore = plan.FinalScore,
                TotalWeight = weight,
                GoalsCount = active.Count,
                OverallProgress = weight > 0 ? decimal.Round(active.Sum(g => g.Weight * g.Progress) / weight, 1) : 0,
            };
        }

        public async Task<ResponseDTO> TeamPlans(int cycleId, PerfCaller caller, string? search, GoalPlanStatus? status, string? departmentCode)
        {
            var cycle = await _db.GoalCycles.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cycleId);
            if (cycle == null) return ResponseDTO.Error("Cycle not found");

            // employees in scope: direct reports, or every active employee for HR
            var users = _db.Users.AsNoTracking().Where(u => u.Status == LoqaHR.Access.Enum.UserStatus.Active);
            if (!caller.IsHr) users = users.Where(u => u.ParentId == caller.UserId);
            if (!string.IsNullOrWhiteSpace(departmentCode)) users = users.Where(u => u.DepartmentCode == departmentCode);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                users = users.Where(u => (u.FirstName + " " + u.LastName).Contains(s) || u.UniqueId!.Contains(s));
            }
            var ids = await users.Select(u => u.Id).Take(3000).ToListAsync();
            var plans = await _db.GoalPlans.AsNoTracking().Where(p => p.CycleId == cycleId && ids.Contains(p.UserId)).ToListAsync();
            var planIds = plans.Select(p => p.Id).ToList();
            var goals = await _db.Goals.AsNoTracking().Where(g => g.PlanId != null && planIds.Contains(g.PlanId.Value)).ToListAsync();
            var people = await _core.PeopleAsync(ids.Select(i => (int?)i).Concat(plans.Select(p => p.ManagerId)));

            var list = ids.Select(id =>
            {
                var plan = plans.FirstOrDefault(p => p.UserId == id) ?? new GoalPlanModel { CycleId = cycleId, UserId = id, Status = GoalPlanStatus.Draft };
                var dto = PlanSummary(plan, cycle, goals.Where(g => g.PlanId == plan.Id && plan.Id > 0).ToList(), people);
                dto.CanApprove = plan.Status == GoalPlanStatus.Submitted;
                dto.CanRate = cycle.Status == GoalCycleStatus.Review && plan.Status is GoalPlanStatus.Approved or GoalPlanStatus.SelfRated;
                return dto;
            })
            .Where(d => status == null || d.Status == status)
            .OrderBy(d => d.Status == GoalPlanStatus.Submitted ? 0 : d.Status == GoalPlanStatus.SelfRated ? 1 : 2)
            .ThenBy(d => d.Employee.Name)
            .ToList();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, list);
        }

        // ================================================================== workflow of a plan

        public async Task<ResponseDTO> Submit(int planId, PerfCaller caller)
        {
            var plan = await _db.GoalPlans.Include(p => p.Cycle).Include(p => p.Goals).FirstOrDefaultAsync(p => p.Id == planId);
            if (plan == null || plan.UserId != caller.UserId) return ResponseDTO.Error("Plan not found");
            var cycle = plan.Cycle!;
            if (cycle.Status is not (GoalCycleStatus.Planning or GoalCycleStatus.InProgress)) return ResponseDTO.Error($"The cycle is {cycle.Status}");
            if (plan.Status is not (GoalPlanStatus.Draft or GoalPlanStatus.Returned)) return ResponseDTO.Error("The plan is already sent");
            var active = plan.Goals.Where(g => g.Status != GoalStatus.Cancelled).ToList();
            var errors = new List<string>();
            if (active.Count < cycle.MinGoals) errors.Add($"At least {cycle.MinGoals} goals");
            if (active.Count > cycle.MaxGoals) errors.Add($"At most {cycle.MaxGoals} goals");
            var total = active.Sum(g => g.Weight);
            if (total != 100) errors.Add($"The weights must total 100 (now {total:0.##})");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            plan.ManagerId ??= await _core.ManagerOfAsync(plan.UserId);
            plan.Status = GoalPlanStatus.Submitted;
            plan.SubmittedAt = DateTime.UtcNow;
            plan.ReturnNote = null;
            plan.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            var name = (await _core.PeopleAsync(new int?[] { plan.UserId }))[plan.UserId].Name;
            await _core.NotifyAsync(plan.ManagerId, $"أرسل {name} أهدافه للاعتماد ({cycle.Name})", $"{name} sent goals for approval ({cycle.Name})");
            return ResponseDTO.Succeeded("Sent");
        }

        public async Task<ResponseDTO> Decide(GoalPlanDecisionDto dto, PerfCaller caller)
        {
            var plan = await _db.GoalPlans.Include(p => p.Cycle).FirstOrDefaultAsync(p => p.Id == dto.PlanId);
            if (plan == null || !await _core.CanManageAsync(caller, plan.UserId)) return ResponseDTO.Error("Plan not found");
            if (plan.Status != GoalPlanStatus.Submitted) return ResponseDTO.Error("The plan is not waiting for approval");
            if (!dto.Approve && string.IsNullOrWhiteSpace(dto.Note)) return ResponseDTO.Error("Write what to change");
            if (dto.Approve)
            {
                plan.Status = GoalPlanStatus.Approved;
                plan.ApprovedAt = DateTime.UtcNow;
                plan.ApprovedBy = caller.UserId;
                plan.ReturnNote = null;
            }
            else
            {
                plan.Status = GoalPlanStatus.Returned;
                plan.ReturnNote = PerformanceCore.Clean(dto.Note, 1000);
            }
            plan.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            await _core.NotifyAsync(plan.UserId,
                dto.Approve ? $"تم اعتماد أهدافك ({plan.Cycle!.Name})" : $"أُعيدت أهدافك للتعديل ({plan.Cycle!.Name})",
                dto.Approve ? $"Your goals are approved ({plan.Cycle.Name})" : $"Your goals were returned for changes ({plan.Cycle.Name})");
            return ResponseDTO.Succeeded(dto.Approve ? "Approved" : "Returned");
        }

        /// <summary>Progress 0..100 of a goal from a value (or the given progress for milestones / no target).</summary>
        public static int ProgressOf(GoalModel g, decimal? value, int? manual)
        {
            int clamp(decimal d) => (int)Math.Clamp(Math.Round(d, MidpointRounding.AwayFromZero), 0, 100);
            if (g.MeasureType == GoalMeasureType.Milestone || value == null || g.TargetValue == null) return Math.Clamp(manual ?? 0, 0, 100);
            var start = g.StartValue ?? 0;
            var span = g.TargetValue.Value - start;
            if (span == 0) return value >= g.TargetValue ? 100 : 0;
            return clamp((value.Value - start) / span * 100);
        }

        public async Task<ResponseDTO> UpdateProgress(GoalProgressDto dto, PerfCaller caller)
        {
            var goal = await _db.Goals.Include(g => g.Plan).Include(g => g.Cycle).FirstOrDefaultAsync(g => g.Id == dto.GoalId);
            if (goal?.Plan == null || !await _core.CanSeeAsync(caller, goal.Plan.UserId)) return ResponseDTO.Error("Goal not found");
            if (goal.Cycle!.Status is not (GoalCycleStatus.InProgress or GoalCycleStatus.Review)) return ResponseDTO.Error($"The cycle is {goal.Cycle.Status}");
            if (goal.Plan.Status is not (GoalPlanStatus.Approved or GoalPlanStatus.SelfRated)) return ResponseDTO.Error("Progress is tracked after the goals are approved");
            if (dto.Progress is < 0 or > 100) return ResponseDTO.Error("Progress is 0 to 100");
            if (dto.Status == GoalStatus.Cancelled && !await _core.CanManageAsync(caller, goal.Plan.UserId))
                return ResponseDTO.Error("Only the manager can cancel a goal");

            var progress = ProgressOf(goal, dto.Value, dto.Progress);
            if (dto.Status == GoalStatus.Completed && goal.MeasureType == GoalMeasureType.Milestone) progress = 100;
            if (dto.Value.HasValue) goal.CurrentValue = dto.Value;
            goal.Progress = progress;
            if (dto.Status.HasValue) goal.Status = dto.Status.Value;
            goal.UpdatedBy = caller.UserId;
            _db.GoalUpdates.Add(new GoalUpdateModel
            {
                Goal = goal, Value = dto.Value, Progress = progress, Note = PerformanceCore.Clean(dto.Note, 1000),
                ByUserId = caller.UserId, CreatedBy = caller.UserId,
            });
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", progress);
        }

        public async Task<ResponseDTO> MidReview(MidReviewDto dto, PerfCaller caller)
        {
            var plan = await _db.GoalPlans.Include(p => p.Cycle).FirstOrDefaultAsync(p => p.Id == dto.PlanId);
            if (plan == null || !await _core.CanManageAsync(caller, plan.UserId)) return ResponseDTO.Error("Plan not found");
            if (plan.Cycle!.Status != GoalCycleStatus.InProgress || plan.Status != GoalPlanStatus.Approved)
                return ResponseDTO.Error("The mid-cycle review is for approved plans while the cycle is in progress");
            var note = PerformanceCore.Clean(dto.Note, 2000);
            if (note == null) return ResponseDTO.Error("Write the review notes");
            plan.MidReviewAt = DateTime.UtcNow;
            plan.MidReviewNote = note;
            plan.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            await _core.NotifyAsync(plan.UserId, "سجّل مديرك مراجعة منتصف الدورة لأهدافك", "Your manager recorded the mid-cycle review of your goals");
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> SelfRate(RatePlanDto dto, PerfCaller caller)
        {
            var plan = await _db.GoalPlans.Include(p => p.Cycle).Include(p => p.Goals).FirstOrDefaultAsync(p => p.Id == dto.PlanId);
            if (plan == null || plan.UserId != caller.UserId) return ResponseDTO.Error("Plan not found");
            if (plan.Cycle!.Status != GoalCycleStatus.Review || plan.Status != GoalPlanStatus.Approved)
                return ResponseDTO.Error("Self rating is done once, in the review of an approved plan");
            var errors = ApplyRatings(plan, dto.Ratings, self: true);
            if (errors.Count > 0) return PerformanceCore.Fail(errors);
            plan.Status = GoalPlanStatus.SelfRated;
            plan.SelfRatedAt = DateTime.UtcNow;
            plan.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            var name = (await _core.PeopleAsync(new int?[] { plan.UserId }))[plan.UserId].Name;
            await _core.NotifyAsync(plan.ManagerId ?? await _core.ManagerOfAsync(plan.UserId),
                $"أكمل {name} تقييمه الذاتي للأهداف", $"{name} completed the goals self rating");
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> Rate(RatePlanDto dto, PerfCaller caller)
        {
            var plan = await _db.GoalPlans.Include(p => p.Cycle).Include(p => p.Goals).FirstOrDefaultAsync(p => p.Id == dto.PlanId);
            if (plan == null || !await _core.CanManageAsync(caller, plan.UserId)) return ResponseDTO.Error("Plan not found");
            if (plan.Cycle!.Status != GoalCycleStatus.Review || plan.Status is not (GoalPlanStatus.Approved or GoalPlanStatus.SelfRated))
                return ResponseDTO.Error("Goals are rated in the review of an approved plan");
            var errors = ApplyRatings(plan, dto.Ratings, self: false);
            if (errors.Count > 0) return PerformanceCore.Fail(errors);
            plan.FinalScore = FinalScore(plan.Goals, plan.Cycle.RatingScale);
            plan.Status = GoalPlanStatus.Rated;
            plan.RatedAt = DateTime.UtcNow;
            plan.RatedBy = caller.UserId;
            plan.ManagerSummary = PerformanceCore.Clean(dto.Summary, 2000);
            plan.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            await _core.NotifyAsync(plan.UserId, "اكتمل تقييم أهدافك", "Your goals have been rated");
            return ResponseDTO.Succeeded("Saved", plan.FinalScore);
        }

        /// <summary>Every goal that is not cancelled gets a rating 1..scale.</summary>
        private static List<string> ApplyRatings(GoalPlanModel plan, List<GoalRatingDto>? ratings, bool self)
        {
            var errors = new List<string>();
            var scale = plan.Cycle!.RatingScale;
            var byGoal = (ratings ?? new()).GroupBy(r => r.GoalId).ToDictionary(g => g.Key, g => g.Last());
            foreach (var g in plan.Goals.Where(g => g.Status != GoalStatus.Cancelled))
            {
                if (!byGoal.TryGetValue(g.Id, out var r) || r.Rating < 1 || r.Rating > scale)
                {
                    errors.Add($"\"{g.Title}\": rating 1 to {scale}");
                    continue;
                }
                if (self) { g.SelfRating = r.Rating; g.SelfComment = PerformanceCore.Clean(r.Comment, 1000); }
                else { g.ManagerRating = r.Rating; g.ManagerComment = PerformanceCore.Clean(r.Comment, 1000); }
            }
            return errors;
        }

        /// <summary>Weighted manager ratings as 0..100.</summary>
        public static decimal? FinalScore(IEnumerable<GoalModel> goals, int scale)
        {
            var rated = goals.Where(g => g.Status != GoalStatus.Cancelled && g.ManagerRating.HasValue && g.Weight > 0).ToList();
            var weight = rated.Sum(g => g.Weight);
            if (weight == 0 || scale <= 0) return null;
            return decimal.Round(rated.Sum(g => g.Weight * g.ManagerRating!.Value / scale) / weight * 100, 2);
        }

        // ================================================================== DTOs

        private async Task<List<GoalDto>> GoalDtosAsync(List<GoalModel> goals, bool withUpdates)
        {
            var ids = goals.Select(g => g.Id).ToList();
            var parentIds = goals.Where(g => g.ParentGoalId.HasValue).Select(g => g.ParentGoalId!.Value).Distinct().ToList();
            var parents = await _db.Goals.AsNoTracking().Where(g => parentIds.Contains(g.Id)).ToDictionaryAsync(g => g.Id, g => g.Title);
            var aligned = await _db.Goals.AsNoTracking().Where(g => g.ParentGoalId != null && ids.Contains(g.ParentGoalId.Value))
                .GroupBy(g => g.ParentGoalId!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            var updates = withUpdates
                ? await _db.GoalUpdates.AsNoTracking().Where(u => ids.Contains(u.GoalId)).OrderByDescending(u => u.Id).ToListAsync()
                : new List<GoalUpdateModel>();
            var people = await _core.PeopleAsync(updates.Select(u => (int?)u.ByUserId));
            return goals.Select(g => new GoalDto
            {
                Id = g.Id, CycleId = g.CycleId, Level = g.Level, PlanId = g.PlanId, DepartmentCode = g.DepartmentCode,
                ParentGoalId = g.ParentGoalId, ParentGoalTitle = g.ParentGoalId.HasValue ? parents.GetValueOrDefault(g.ParentGoalId.Value) : null,
                Title = g.Title, Description = g.Description, MeasureType = g.MeasureType, StartValue = g.StartValue, TargetValue = g.TargetValue,
                CurrentValue = g.CurrentValue, Unit = g.Unit, Weight = g.Weight, DueDate = g.DueDate, Progress = g.Progress, Status = g.Status,
                SelfRating = g.SelfRating, SelfComment = g.SelfComment, ManagerRating = g.ManagerRating, ManagerComment = g.ManagerComment,
                AlignedCount = aligned.GetValueOrDefault(g.Id),
                Updates = updates.Where(u => u.GoalId == g.Id).Take(20).Select(u => new GoalUpdateDto
                {
                    Id = u.Id, Value = u.Value, Progress = u.Progress, Note = u.Note, ByName = PerformanceCore.Name(people, u.ByUserId), CreatedAt = u.CreatedAt,
                }).ToList(),
            }).ToList();
        }
    }
}
