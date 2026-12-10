using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Learning;
using LoqaHR.Dtos.Learning;
using LoqaHR.Dtos.Performance;
using LoqaHR.Services.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Learning
{
    /// <summary>
    /// Mandatory learning plans: courses every employee of a target (everyone, a department, a job position
    /// or named employees) must complete within N days of the plan start or of his hire date. A course with a
    /// validity must be completed again once the last completion expired. Compliance is computed live from
    /// the learning record and the open enrollments.
    /// </summary>
    public interface ILearningPlanService
    {
        Task<ResponseDTO> Plans();
        Task<ResponseDTO> SavePlan(SaveLearningPlanDto dto, int userId);
        Task<ResponseDTO> DeletePlan(int id);
        Task<ResponseDTO> Compliance(int planId, PerfCaller caller, MandatoryStatus? status);
        Task<ResponseDTO> TeamMandatory(PerfCaller caller, MandatoryStatus? status);
    }

    public class LearningPlanService : ILearningPlanService
    {
        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;

        public LearningPlanService(AppDbContext db, PerformanceCore core)
        {
            _db = db;
            _core = core;
        }

        public async Task<ResponseDTO> Plans()
        {
            var plans = await _db.LearningPlans.AsNoTracking().Include(p => p.Courses).ThenInclude(c => c.Course).Include(p => p.Targets)
                .OrderByDescending(p => p.IsActive).ThenBy(p => p.Name).ToListAsync();
            var all = await AssignmentsAsync(_db, plans.Where(p => p.IsActive).ToList(), null);
            var names = await TargetNamesAsync(plans.SelectMany(p => p.Targets).ToList());
            var list = plans.Select(p =>
            {
                var mine = all.Where(a => a.PlanId == p.Id).ToList();
                return new LearningPlanDto
                {
                    Id = p.Id, Name = p.Name, Description = p.Description, StartDate = p.StartDate, DueDays = p.DueDays, IsActive = p.IsActive,
                    Courses = p.Courses.Select(c => new LookupDto { Id = c.CourseId, Name = c.Course?.Title ?? "#" + c.CourseId }).ToList(),
                    Targets = p.Targets.Select(t => new PlanTargetDto { TargetType = t.TargetType, TargetValue = t.TargetValue, TargetName = names.GetValueOrDefault((t.TargetType, t.TargetValue ?? "")) }).ToList(),
                    Assigned = mine.Select(a => a.Employee.Id).Distinct().Count(),
                    Completed = mine.Count(a => a.Status == MandatoryStatus.Completed),
                    Overdue = mine.Count(a => a.Status is MandatoryStatus.Overdue or MandatoryStatus.Expired),
                    Compliance = mine.Count == 0 ? 0 : decimal.Round(100m * mine.Count(a => a.Status == MandatoryStatus.Completed) / mine.Count, 1),
                };
            }).ToList();
            return ResponseDTO.Succeeded(LearningService.Ok, list);
        }

        private async Task<Dictionary<(PlanTargetType, string), string>> TargetNamesAsync(List<LearningPlanTargetModel> targets)
        {
            var map = new Dictionary<(PlanTargetType, string), string>();
            var jobIds = targets.Where(t => t.TargetType == PlanTargetType.JobPosition && int.TryParse(t.TargetValue, out _)).Select(t => int.Parse(t.TargetValue!)).ToList();
            foreach (var j in await _db.JobPositions.AsNoTracking().Where(j => jobIds.Contains(j.Id)).Select(j => new { j.Id, j.Title }).ToListAsync())
                map[(PlanTargetType.JobPosition, j.Id.ToString())] = j.Title;
            var userIds = targets.Where(t => t.TargetType == PlanTargetType.Employee && int.TryParse(t.TargetValue, out _)).Select(t => (int?)int.Parse(t.TargetValue!)).ToList();
            foreach (var p in (await _core.PeopleAsync(userIds)).Values) map[(PlanTargetType.Employee, p.Id.ToString())] = p.Name;
            foreach (var t in targets.Where(t => t.TargetType == PlanTargetType.Department)) map[(PlanTargetType.Department, t.TargetValue ?? "")] = t.TargetValue ?? "";
            return map;
        }

        public async Task<ResponseDTO> SavePlan(SaveLearningPlanDto dto, int userId)
        {
            var errors = new List<string>();
            var name = PerformanceCore.Clean(dto.Name, 150);
            var start = PerformanceCore.Date(dto.StartDate);
            if (name == null) errors.Add("Name is required");
            if (start == null) errors.Add("Start date is required");
            if (dto.DueDays is < 1 or > 730) errors.Add("Days to complete are 1 to 730");
            var courseIds = (dto.CourseIds ?? new()).Distinct().ToList();
            if (courseIds.Count == 0) errors.Add("Choose at least one course");
            else if (await _db.Courses.CountAsync(c => courseIds.Contains(c.Id)) != courseIds.Count) errors.Add("Course not found");
            var targets = (dto.Targets ?? new()).Select(t => new PlanTargetDto { TargetType = t.TargetType, TargetValue = PerformanceCore.Clean(t.TargetValue, 50) }).ToList();
            if (targets.Count == 0) errors.Add("Choose who the plan is for");
            if (targets.Any(t => t.TargetType != PlanTargetType.AllEmployees && t.TargetValue == null)) errors.Add("Each target needs a value");
            if (targets.Any(t => t.TargetType is PlanTargetType.JobPosition or PlanTargetType.Employee && !int.TryParse(t.TargetValue, out _))) errors.Add("Job and employee targets are ids");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            LearningPlanModel p;
            if (dto.Id > 0)
            {
                var found = await _db.LearningPlans.Include(x => x.Courses).Include(x => x.Targets).FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Plan not found");
                p = found;
            }
            else
            {
                p = new LearningPlanModel { CreatedBy = userId };
                _db.LearningPlans.Add(p);
            }
            p.Name = name!;
            p.Description = PerformanceCore.Clean(dto.Description, 1000);
            p.StartDate = start!.Value;
            p.DueDays = dto.DueDays;
            p.IsActive = dto.IsActive;
            p.UpdatedBy = userId;
            _db.LearningPlanCourses.RemoveRange(p.Courses.Where(c => !courseIds.Contains(c.CourseId)));
            foreach (var id in courseIds.Where(id => p.Courses.All(c => c.CourseId != id)))
                p.Courses.Add(new LearningPlanCourseModel { CourseId = id, CreatedBy = userId });
            _db.LearningPlanTargets.RemoveRange(p.Targets);
            p.Targets.Clear();
            foreach (var t in targets.DistinctBy(t => (t.TargetType, t.TargetValue)))
                p.Targets.Add(new LearningPlanTargetModel { TargetType = t.TargetType, TargetValue = t.TargetType == PlanTargetType.AllEmployees ? null : t.TargetValue, CreatedBy = userId });
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", p.Id);
        }

        public async Task<ResponseDTO> DeletePlan(int id)
        {
            var p = await _db.LearningPlans.FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return ResponseDTO.Error("Plan not found");
            if (await _db.Enrollments.AnyAsync(e => e.LearningPlanId == id)) return ResponseDTO.Error("Employees were enrolled from this plan: deactivate it instead");
            _db.LearningPlans.Remove(p);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        public async Task<ResponseDTO> Compliance(int planId, PerfCaller caller, MandatoryStatus? status)
        {
            var plan = await _db.LearningPlans.AsNoTracking().Include(p => p.Courses).ThenInclude(c => c.Course).Include(p => p.Targets).FirstOrDefaultAsync(p => p.Id == planId);
            if (plan == null) return ResponseDTO.Error("Plan not found");
            var scope = caller.IsHr ? null : await _core.TeamIds(caller.UserId).ToListAsync();
            var rows = await AssignmentsAsync(_db, new() { plan }, scope);
            if (status.HasValue) rows = rows.Where(r => r.Status == status).ToList();
            return ResponseDTO.Succeeded(LearningService.Ok, rows.OrderByDescending(r => r.Status).ThenBy(r => r.DueDate).ToList());
        }

        /// <summary>Mandatory courses of my team (HR: everyone) across the active plans.</summary>
        public async Task<ResponseDTO> TeamMandatory(PerfCaller caller, MandatoryStatus? status)
        {
            var plans = await _db.LearningPlans.AsNoTracking().Include(p => p.Courses).ThenInclude(c => c.Course).Include(p => p.Targets).Where(p => p.IsActive).ToListAsync();
            var scope = caller.IsHr ? null : await _core.TeamIds(caller.UserId).ToListAsync();
            var rows = await AssignmentsAsync(_db, plans, scope);
            if (status.HasValue) rows = rows.Where(r => r.Status == status).ToList();
            return ResponseDTO.Succeeded(LearningService.Ok, rows.OrderByDescending(r => r.Status).ThenBy(r => r.DueDate).Take(3000).ToList());
        }

        /// <summary>My mandatory courses across the active plans.</summary>
        public static async Task<List<MandatoryCourseDto>> MandatoryForAsync(AppDbContext db, int userId)
        {
            var plans = await db.LearningPlans.AsNoTracking().Include(p => p.Courses).ThenInclude(c => c.Course).Include(p => p.Targets).Where(p => p.IsActive).ToListAsync();
            return await AssignmentsAsync(db, plans, new List<int> { userId });
        }

        private sealed record Person(int Id, string Name, string? UniqueId, string? JobName, string? DepartmentCode, DateTime? DateOfJoining);

        /// <summary>Every (employee, course) a plan assigns, with its status. scope = only these employees (null = everyone).</summary>
        public static async Task<List<MandatoryCourseDto>> AssignmentsAsync(AppDbContext db, List<LearningPlanModel> plans, List<int>? scope)
        {
            var result = new List<MandatoryCourseDto>();
            if (plans.Count == 0) return result;
            var users = db.Users.AsNoTracking().Where(u => u.Status == LoqaHR.Access.Enum.UserStatus.Active);
            if (scope != null) users = users.Where(u => scope.Contains(u.Id));
            var people = await users.Select(u => new Person(u.Id, (u.FirstName + " " + (u.LastName ?? "")).Trim(), u.UniqueId, u.JobName, u.DepartmentCode, u.DateOfJoining))
                .ToListAsync();
            if (people.Count == 0) return result;

            var jobIds = plans.SelectMany(p => p.Targets).Where(t => t.TargetType == PlanTargetType.JobPosition && int.TryParse(t.TargetValue, out _))
                .Select(t => int.Parse(t.TargetValue!)).Distinct().ToList();
            var jobTitles = await db.JobPositions.AsNoTracking().Where(j => jobIds.Contains(j.Id)).ToDictionaryAsync(j => j.Id, j => j.Title);
            var courseIds = plans.SelectMany(p => p.Courses).Select(c => c.CourseId).Distinct().ToList();
            var ids = people.Select(p => p.Id).ToList();
            var records = await db.LearningRecords.AsNoTracking().Where(r => r.CourseId != null && courseIds.Contains(r.CourseId.Value) && ids.Contains(r.UserId))
                .Select(r => new { r.UserId, CourseId = r.CourseId!.Value, r.CompletedOn, r.ExpiresOn }).ToListAsync();
            var open = await db.Enrollments.AsNoTracking().Where(e => courseIds.Contains(e.CourseId) && ids.Contains(e.UserId)
                    && (e.Status == EnrollmentStatus.PendingApproval || e.Status == EnrollmentStatus.Enrolled))
                .Select(e => new { e.UserId, e.CourseId }).ToListAsync();
            var today = DateTime.UtcNow.Date;

            foreach (var plan in plans)
            {
                bool matches(Person u) => plan.Targets.Any(t => t.TargetType switch
                {
                    PlanTargetType.AllEmployees => true,
                    PlanTargetType.Department => string.Equals(u.DepartmentCode, t.TargetValue, StringComparison.OrdinalIgnoreCase),
                    PlanTargetType.JobPosition => int.TryParse(t.TargetValue, out var j) && jobTitles.TryGetValue(j, out var title)
                                                  && string.Equals(u.JobName?.Trim(), title, StringComparison.OrdinalIgnoreCase),
                    PlanTargetType.Employee => t.TargetValue == u.Id.ToString(),
                    _ => false,
                });
                foreach (var u in people.Where(u => matches(u)))
                {
                    var from = u.DateOfJoining.HasValue && u.DateOfJoining.Value.Date > plan.StartDate.Date ? u.DateOfJoining.Value.Date : plan.StartDate.Date;
                    var due = from.AddDays(plan.DueDays);
                    foreach (var c in plan.Courses)
                    {
                        var last = records.Where(r => r.UserId == u.Id && r.CourseId == c.CourseId).OrderByDescending(r => r.CompletedOn).FirstOrDefault();
                        MandatoryStatus st;
                        var expired = last?.ExpiresOn != null && last.ExpiresOn < today;
                        if (last != null && !expired) st = MandatoryStatus.Completed;
                        else if (open.Any(o => o.UserId == u.Id && o.CourseId == c.CourseId)) st = MandatoryStatus.InProgress;
                        else if (expired) st = MandatoryStatus.Expired;
                        else st = due < today ? MandatoryStatus.Overdue : MandatoryStatus.Pending;
                        result.Add(new MandatoryCourseDto
                        {
                            PlanId = plan.Id, PlanName = plan.Name,
                            Employee = new PerfPersonDto { Id = u.Id, Name = u.Name, Code = u.UniqueId, JobName = u.JobName, DepartmentCode = u.DepartmentCode },
                            CourseId = c.CourseId, CourseTitle = c.Course?.Title ?? "#" + c.CourseId, CourseCode = c.Course?.Code,
                            DueDate = expired ? last!.ExpiresOn!.Value : due, Status = st, CompletedOn = last?.CompletedOn, ExpiresOn = last?.ExpiresOn,
                        });
                    }
                }
            }
            return result;
        }
    }
}
