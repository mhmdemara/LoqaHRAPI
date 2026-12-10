using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Performance;
using LoqaHR.Dtos.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Performance
{
    /// <summary>
    /// Competency framework: the 360 competencies get proficiency levels (1..5), job positions get the
    /// levels they need, and employees get their current level (manager / HR) — the gaps feed IDPs.
    /// </summary>
    public interface ICompetencyFramework
    {
        Task<ResponseDTO> Competencies();
        Task<ResponseDTO> SaveLevels(SaveCompetencyLevelsDto dto, int userId);
        Task<ResponseDTO> JobProfiles();
        Task<ResponseDTO> SaveJobProfile(SaveJobCompetenciesDto dto, int userId);
        Task<ResponseDTO> EmployeeCompetencies(int employeeId, PerfCaller caller);
        Task<ResponseDTO> Assess(AssessCompetencyDto dto, PerfCaller caller);
    }

    public class CompetencyFrameworkService : ICompetencyFramework
    {
        public const int MaxLevel = 5;

        /// <summary>Level names given to a competency that has none yet.</summary>
        public static readonly (int Level, string Name)[] DefaultLevels =
        {
            (1, "أساسي / Basic"), (2, "نامٍ / Developing"), (3, "متمكن / Proficient"), (4, "متقدم / Advanced"), (5, "خبير / Expert"),
        };

        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;

        public CompetencyFrameworkService(AppDbContext db, PerformanceCore core)
        {
            _db = db;
            _core = core;
        }

        public async Task<ResponseDTO> Competencies()
        {
            var comps = await _db.EvalCompetencies.AsNoTracking().OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToListAsync();
            var levels = await _db.CompetencyLevels.AsNoTracking().ToListAsync();
            var jobs = await _db.JobCompetencies.AsNoTracking().GroupBy(j => j.CompetencyId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            var list = comps.Select(c => new CompetencyDto
            {
                Id = c.Id,
                Name = c.Name,
                NameAr = c.NameAr,
                Description = c.Description,
                IsActive = c.IsActive,
                JobsCount = jobs.TryGetValue(c.Id, out var n) ? n : 0,
                Levels = LevelsOf(c.Id, levels),
            }).ToList();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, list);
        }

        /// <summary>Saved levels, or the default names when the competency has none.</summary>
        private static List<CompetencyLevelDto> LevelsOf(int competencyId, List<CompetencyLevelModel> all)
        {
            var own = all.Where(l => l.CompetencyId == competencyId).OrderBy(l => l.Level)
                .Select(l => new CompetencyLevelDto { Level = l.Level, Name = l.Name, Description = l.Description }).ToList();
            return own.Count > 0 ? own : DefaultLevels.Select(d => new CompetencyLevelDto { Level = d.Level, Name = d.Name }).ToList();
        }

        public async Task<ResponseDTO> SaveLevels(SaveCompetencyLevelsDto dto, int userId)
        {
            if (!await _db.EvalCompetencies.AnyAsync(c => c.Id == dto.CompetencyId)) return ResponseDTO.Error("Competency not found");
            var errors = new List<string>();
            var input = dto.Levels ?? new();
            if (input.Count == 0) errors.Add("Add at least one level");
            if (input.Any(l => l.Level < 1 || l.Level > MaxLevel)) errors.Add($"Levels are 1 to {MaxLevel}");
            if (input.GroupBy(l => l.Level).Any(g => g.Count() > 1)) errors.Add("Each level can be used once");
            if (input.Any(l => string.IsNullOrWhiteSpace(l.Name))) errors.Add("Each level needs a name");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            var existing = await _db.CompetencyLevels.Where(l => l.CompetencyId == dto.CompetencyId).ToListAsync();
            _db.CompetencyLevels.RemoveRange(existing.Where(e => input.All(i => i.Level != e.Level)));
            foreach (var i in input)
            {
                var row = existing.FirstOrDefault(e => e.Level == i.Level);
                if (row == null)
                {
                    row = new CompetencyLevelModel { CompetencyId = dto.CompetencyId, Level = i.Level, CreatedBy = userId };
                    _db.CompetencyLevels.Add(row);
                }
                row.Name = PerformanceCore.Clean(i.Name, 100)!;
                row.Description = PerformanceCore.Clean(i.Description, 1000);
                row.UpdatedBy = userId;
            }
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> JobProfiles()
        {
            var jobs = await _db.JobPositions.AsNoTracking().Where(j => j.IsActive).OrderBy(j => j.Title)
                .Select(j => new { j.Id, j.Title, j.Code, Dept = j.Department != null ? j.Department.Name : null }).ToListAsync();
            var reqs = await _db.JobCompetencies.AsNoTracking().ToListAsync();
            var names = await _db.EvalCompetencies.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name);
            var list = jobs.Select(j => new JobProfileDto
            {
                JobPositionId = j.Id,
                Title = j.Title,
                Code = j.Code,
                DepartmentName = j.Dept,
                Competencies = reqs.Where(r => r.JobPositionId == j.Id)
                    .Select(r => new JobCompetencyDto { CompetencyId = r.CompetencyId, CompetencyName = names.GetValueOrDefault(r.CompetencyId), RequiredLevel = r.RequiredLevel })
                    .OrderBy(r => r.CompetencyName).ToList(),
            }).ToList();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, list);
        }

        public async Task<ResponseDTO> SaveJobProfile(SaveJobCompetenciesDto dto, int userId)
        {
            if (!await _db.JobPositions.AnyAsync(j => j.Id == dto.JobPositionId)) return ResponseDTO.Error("Job position not found");
            var input = dto.Competencies ?? new();
            var errors = new List<string>();
            if (input.Any(c => c.RequiredLevel < 1 || c.RequiredLevel > MaxLevel)) errors.Add($"Required levels are 1 to {MaxLevel}");
            if (input.GroupBy(c => c.CompetencyId).Any(g => g.Count() > 1)) errors.Add("Each competency can be used once");
            var ids = input.Select(c => c.CompetencyId).Distinct().ToList();
            if (await _db.EvalCompetencies.CountAsync(c => ids.Contains(c.Id)) != ids.Count) errors.Add("Competency not found");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            var existing = await _db.JobCompetencies.Where(j => j.JobPositionId == dto.JobPositionId).ToListAsync();
            _db.JobCompetencies.RemoveRange(existing.Where(e => !ids.Contains(e.CompetencyId)));
            foreach (var i in input)
            {
                var row = existing.FirstOrDefault(e => e.CompetencyId == i.CompetencyId);
                if (row == null)
                {
                    row = new JobCompetencyModel { JobPositionId = dto.JobPositionId, CompetencyId = i.CompetencyId, CreatedBy = userId };
                    _db.JobCompetencies.Add(row);
                }
                row.RequiredLevel = i.RequiredLevel;
                row.UpdatedBy = userId;
            }
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }

        /// <summary>Job position of an employee: the active position whose title is his job name.</summary>
        public static async Task<(int? Id, string? Title)> JobOfAsync(AppDbContext db, string? jobName)
        {
            if (string.IsNullOrWhiteSpace(jobName)) return (null, null);
            var name = jobName.Trim();
            var job = await db.JobPositions.AsNoTracking().Where(j => j.IsActive && j.Title == name).Select(j => new { j.Id, j.Title }).FirstOrDefaultAsync();
            return job == null ? (null, null) : (job.Id, job.Title);
        }

        public async Task<ResponseDTO> EmployeeCompetencies(int employeeId, PerfCaller caller)
        {
            if (!await _core.CanSeeAsync(caller, employeeId)) return ResponseDTO.Error("Employee not found");
            var people = await _core.PeopleAsync(new int?[] { employeeId });
            if (!people.ContainsKey(employeeId)) return ResponseDTO.Error("Employee not found");
            var person = people[employeeId];
            return ResponseDTO.Succeeded(PerformanceCore.Ok, await GapsAsync(_db, person, await _core.CanManageAsync(caller, employeeId)));
        }

        /// <summary>Required levels of the employee's job and his current levels (also competencies outside the job he was assessed in).</summary>
        public static async Task<EmployeeCompetenciesDto> GapsAsync(AppDbContext db, PerfPersonDto person, bool canAssess)
        {
            var (jobId, jobTitle) = await JobOfAsync(db, person.JobName);
            var required = jobId.HasValue
                ? await db.JobCompetencies.AsNoTracking().Where(j => j.JobPositionId == jobId).ToDictionaryAsync(j => j.CompetencyId, j => j.RequiredLevel)
                : new Dictionary<int, int>();
            var current = await db.EmployeeCompetencies.AsNoTracking().Where(e => e.UserId == person.Id).ToDictionaryAsync(e => e.CompetencyId);
            var ids = required.Keys.Union(current.Keys).ToList();
            var names = await db.EvalCompetencies.AsNoTracking().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name);
            var rows = ids.Select(id =>
            {
                int? req = required.TryGetValue(id, out var r) ? r : null;
                current.TryGetValue(id, out var cur);
                return new CompetencyGapDto
                {
                    CompetencyId = id,
                    CompetencyName = names.GetValueOrDefault(id) ?? "#" + id,
                    RequiredLevel = req,
                    CurrentLevel = cur?.Level,
                    Gap = req.HasValue ? Math.Max(0, req.Value - (cur?.Level ?? 0)) : 0,
                    Note = cur?.Note,
                    AssessedAt = cur?.AssessedAt,
                };
            }).OrderByDescending(r => r.Gap).ThenBy(r => r.CompetencyName).ToList();
            return new EmployeeCompetenciesDto { Employee = person, JobPositionId = jobId, JobTitle = jobTitle, Competencies = rows, CanAssess = canAssess };
        }

        public async Task<ResponseDTO> Assess(AssessCompetencyDto dto, PerfCaller caller)
        {
            if (!await _core.CanManageAsync(caller, dto.UserId)) return ResponseDTO.Error("Only the manager or HR can assess");
            if (!await _db.EvalCompetencies.AnyAsync(c => c.Id == dto.CompetencyId)) return ResponseDTO.Error("Competency not found");
            if (dto.Level is < 1 or > MaxLevel) return ResponseDTO.Error($"Levels are 1 to {MaxLevel}");
            var row = await _db.EmployeeCompetencies.FirstOrDefaultAsync(e => e.UserId == dto.UserId && e.CompetencyId == dto.CompetencyId);
            if (dto.Level == null)
            {
                if (row != null) _db.EmployeeCompetencies.Remove(row);
            }
            else
            {
                if (row == null)
                {
                    row = new EmployeeCompetencyModel { UserId = dto.UserId, CompetencyId = dto.CompetencyId, CreatedBy = caller.UserId };
                    _db.EmployeeCompetencies.Add(row);
                }
                row.Level = dto.Level.Value;
                row.Note = PerformanceCore.Clean(dto.Note, 500);
                row.AssessedBy = caller.UserId;
                row.AssessedAt = DateTime.UtcNow;
                row.UpdatedBy = caller.UserId;
            }
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }
    }
}
