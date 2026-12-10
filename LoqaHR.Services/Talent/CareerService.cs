using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Access.Models.Talent;
using LoqaHR.Dtos.Performance;
using LoqaHR.Dtos.Talent;
using LoqaHR.Services.Performance;
using LoqaHR.Services.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Talent
{
    /// <summary>
    /// Career paths (job → next job) and internal opportunities: openings published on the "Internal"
    /// channel. An employee applies with a candidate profile linked to his account, so the application
    /// goes into the normal recruitment pipeline with source "Internal".
    /// </summary>
    public interface ICareerService
    {
        Task<ResponseDTO> Paths();
        Task<ResponseDTO> SavePath(SaveCareerPathDto dto, int userId);
        Task<ResponseDTO> DeletePath(int id);
        Task<ResponseDTO> Career(int employeeId, PerfCaller caller);
        Task<ResponseDTO> Opportunities(int userId);
        Task<ResponseDTO> Apply(InternalApplyDto dto, int userId);
        Task<ResponseDTO> MyApplications(int userId);
        Task<ResponseDTO> Withdraw(int applicationId, int userId);
    }

    public class CareerService : ICareerService
    {
        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;
        private readonly RecruitmentCore _rec;

        public CareerService(AppDbContext db, PerformanceCore core, RecruitmentCore rec)
        {
            _db = db;
            _core = core;
            _rec = rec;
        }

        // ================================================================== career paths

        public async Task<ResponseDTO> Paths() => ResponseDTO.Succeeded(PerformanceCore.Ok, await PathDtos(_db.CareerPaths.AsNoTracking()));

        private static async Task<List<CareerPathDto>> PathDtos(IQueryable<CareerPathModel> q) =>
            await q.OrderBy(p => p.FromJobPosition!.Title).ThenBy(p => p.MoveType).ThenBy(p => p.ToJobPosition!.Title)
                .Select(p => new CareerPathDto
                {
                    Id = p.Id, FromJobPositionId = p.FromJobPositionId, FromTitle = p.FromJobPosition!.Title, ToJobPositionId = p.ToJobPositionId,
                    ToTitle = p.ToJobPosition!.Title, MoveType = p.MoveType, TypicalYears = p.TypicalYears, Notes = p.Notes,
                }).ToListAsync();

        public async Task<ResponseDTO> SavePath(SaveCareerPathDto dto, int userId)
        {
            var errors = new List<string>();
            if (dto.FromJobPositionId == dto.ToJobPositionId) errors.Add("The two jobs must differ");
            if (await _db.JobPositions.CountAsync(j => j.Id == dto.FromJobPositionId || j.Id == dto.ToJobPositionId) < 2) errors.Add("Job position not found");
            if (!Enum.IsDefined(dto.MoveType)) errors.Add("Invalid move type");
            if (dto.TypicalYears is < 0 or > 40) errors.Add("Typical years are 0 to 40");
            if (await _db.CareerPaths.AnyAsync(p => p.Id != dto.Id && p.FromJobPositionId == dto.FromJobPositionId && p.ToJobPositionId == dto.ToJobPositionId))
                errors.Add("This path already exists");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);
            CareerPathModel p;
            if (dto.Id > 0)
            {
                var found = await _db.CareerPaths.FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Path not found");
                p = found;
            }
            else
            {
                p = new CareerPathModel { CreatedBy = userId };
                _db.CareerPaths.Add(p);
            }
            p.FromJobPositionId = dto.FromJobPositionId;
            p.ToJobPositionId = dto.ToJobPositionId;
            p.MoveType = dto.MoveType;
            p.TypicalYears = dto.TypicalYears;
            p.Notes = PerformanceCore.Clean(dto.Notes, 1000);
            p.UpdatedBy = userId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", p.Id);
        }

        public async Task<ResponseDTO> DeletePath(int id)
        {
            var p = await _db.CareerPaths.FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return ResponseDTO.Error("Path not found");
            _db.CareerPaths.Remove(p);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        /// <summary>The employee's next jobs with his competency gap to each, his latest box and the positions he succeeds.</summary>
        public async Task<ResponseDTO> Career(int employeeId, PerfCaller caller)
        {
            if (!await _core.CanSeeAsync(caller, employeeId)) return ResponseDTO.Error("Employee not found");
            var people = await _core.PeopleAsync(new int?[] { employeeId });
            if (!people.TryGetValue(employeeId, out var person)) return ResponseDTO.Error("Employee not found");
            var (jobId, jobTitle) = await CompetencyFrameworkService.JobOfAsync(_db, person.JobName);
            var dto = new MyCareerDto { Employee = person, JobPositionId = jobId, JobTitle = jobTitle };
            if (jobId.HasValue)
            {
                var paths = await PathDtos(_db.CareerPaths.AsNoTracking().Where(p => p.FromJobPositionId == jobId));
                var current = await _db.EmployeeCompetencies.AsNoTracking().Where(e => e.UserId == employeeId).ToDictionaryAsync(e => e.CompetencyId, e => e.Level);
                var open = await InternalOpenings().Select(o => o.JobTitle).ToListAsync();
                var toIds = paths.Select(p => p.ToJobPositionId).ToList();
                var required = await _db.JobCompetencies.AsNoTracking().Where(j => toIds.Contains(j.JobPositionId))
                    .Select(j => new { j.JobPositionId, j.CompetencyId, j.RequiredLevel, Name = j.Competency!.Name }).ToListAsync();
                foreach (var p in paths)
                {
                    var req = required.Where(r => r.JobPositionId == p.ToJobPositionId).ToList();
                    var gaps = req.Select(r =>
                    {
                        int? cur = current.TryGetValue(r.CompetencyId, out var c) ? c : null;
                        return new CompetencyGapDto
                        {
                            CompetencyId = r.CompetencyId, CompetencyName = r.Name, RequiredLevel = r.RequiredLevel, CurrentLevel = cur,
                            Gap = Math.Max(0, r.RequiredLevel - (cur ?? 0)),
                        };
                    }).OrderByDescending(g => g.Gap).ThenBy(g => g.CompetencyName).ToList();
                    dto.NextJobs.Add(new NextJobDto
                    {
                        Path = p, Gaps = gaps,
                        Fit = req.Count == 0 ? null : decimal.Round(gaps.Count(g => g.Gap == 0) * 100m / req.Count, 0),
                        OpenOpenings = open.Count(t => string.Equals(t.Trim(), p.ToTitle.Trim(), StringComparison.OrdinalIgnoreCase)),
                    });
                }
            }
            var latest = await TalentReviewService.LatestAsync(_db, new List<int> { employeeId });
            // the box itself is shared with the employee only by managers / HR
            if (caller.UserId != employeeId && latest.TryGetValue(employeeId, out var l))
                dto.LatestBox = TalentReviewService.BoxOf(l.Entry.FinalPerformance, l.Entry.FinalPotential);
            dto.SuccessorFor = await _db.Successors.AsNoTracking()
                .Where(s => s.UserId == employeeId && s.Status == SuccessorStatus.Approved && s.Position!.IsActive)
                .Select(s => s.Position!.JobPosition!.Title).ToListAsync();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, dto);
        }

        // ================================================================== internal opportunities

        private IQueryable<JobOpeningModel> InternalOpenings()
        {
            var now = DateTime.UtcNow;
            return _db.JobOpenings.AsNoTracking()
                .Where(o => o.Status == JobOpeningStatus.Published && (o.CloseDate == null || o.CloseDate >= now.Date)
                            && o.Channels.Any(c => c.Channel == PostingChannel.Internal && (c.EndedAt == null || c.EndedAt > now)));
        }

        private Task<CandidateModel?> MyCandidateAsync(int userId) =>
            _db.Candidates.FirstOrDefaultAsync(c => c.EmployeeUserId == userId && !c.IsAnonymized);

        public async Task<ResponseDTO> Opportunities(int userId)
        {
            var openings = await InternalOpenings().OrderByDescending(o => o.PublishedAt).ToListAsync();
            var me = await MyCandidateAsync(userId);
            var apps = me == null
                ? new Dictionary<int, JobApplicationModel>()
                : await _db.JobApplications.AsNoTracking().Where(a => a.CandidateId == me.Id && a.Stage != ApplicationStage.Withdrawn)
                    .ToDictionaryAsync(a => a.JobOpeningId);
            var jobName = await _db.Users.Where(u => u.Id == userId).Select(u => u.JobName).FirstOrDefaultAsync();
            var (jobId, _) = await CompetencyFrameworkService.JobOfAsync(_db, jobName);
            var next = jobId.HasValue
                ? await _db.CareerPaths.AsNoTracking().Where(p => p.FromJobPositionId == jobId).Select(p => p.ToJobPosition!.Title).ToListAsync()
                : new List<string>();
            var list = openings.Select(o =>
            {
                apps.TryGetValue(o.Id, out var a);
                return new InternalOpeningDto
                {
                    Id = o.Id, ReferenceNumber = o.ReferenceNumber, Title = o.Title, TitleAr = o.TitleAr, DepartmentCode = o.DepartmentCode,
                    WorkLocation = o.WorkLocation, Description = o.Description, Requirements = o.Requirements, MinExperienceYears = o.MinExperienceYears,
                    CloseDate = o.CloseDate,
                    MatchesMyPath = next.Any(t => string.Equals(t.Trim(), o.JobTitle.Trim(), StringComparison.OrdinalIgnoreCase)),
                    MyApplicationNumber = a?.ApplicationNumber, MyStatus = a == null ? null : ApplicationStages.PublicStatus(a.Stage),
                };
            }).OrderByDescending(o => o.MatchesMyPath).ToList();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, list);
        }

        public async Task<ResponseDTO> Apply(InternalApplyDto dto, int userId)
        {
            var opening = await _db.JobOpenings.FirstOrDefaultAsync(o => o.Id == dto.OpeningId);
            if (opening == null || !await InternalOpenings().AnyAsync(o => o.Id == dto.OpeningId)) return ResponseDTO.Error("This job is no longer open");
            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null) return ResponseDTO.Error("User not found");
            if (string.IsNullOrWhiteSpace(user.Email)) return ResponseDTO.Error("Your account has no email: ask HR to add it");

            var candidate = await MyCandidateAsync(userId);
            if (candidate == null)
            {
                // one profile per email: link an existing profile with the same email, otherwise create one
                var email = user.Email.Trim().ToLowerInvariant();
                candidate = await _db.Candidates.FirstOrDefaultAsync(c => c.Email == email && !c.IsAnonymized);
                if (candidate != null && candidate.EmployeeUserId.HasValue && candidate.EmployeeUserId != userId)
                    return ResponseDTO.Error("Your email is used by another candidate profile: contact HR");
                if (candidate == null)
                {
                    candidate = new CandidateModel
                    {
                        CandidateNumber = await _rec.NextNumberAsync("CAN", opening.TenantId),
                        FullName = $"{user.FirstName} {user.LastName}".Trim(),
                        Email = email,
                        Mobile = user.PhoneNumber,
                        CurrentJobTitle = user.JobName,
                        Source = CandidateSource.Internal,
                        ConsentAt = DateTime.UtcNow,
                        TenantId = opening.TenantId,
                        CreatedBy = userId,
                    };
                    _db.Candidates.Add(candidate);
                }
                candidate.EmployeeUserId = userId;
            }

            var (app, reactivated, error) = await ApplicationStages.CreateOrReactivateAsync(_db, _rec, candidate, opening, CandidateSource.Internal,
                null, null, dto.CoverLetter, userId, null, ignoreFilters: false);
            if (app == null) return ResponseDTO.Error("You already applied to this job");
            await _db.SaveChangesAsync();
            await _rec.FlushPendingAuditsAsync();
            var manager = user.ParentId;
            foreach (var to in new[] { opening.RecruiterId, opening.HiringManagerId }.Where(x => x.HasValue).Distinct())
                await _rec.NotifyAsync(to, $"New internal application {app.ApplicationNumber} on {opening.ReferenceNumber} - {opening.Title}");
            if (manager.HasValue)
                await _core.NotifyAsync(manager, $"تقدّم {candidate.FullName} لفرصة داخلية: {opening.Title}", $"{candidate.FullName} applied to the internal job {opening.Title}");
            return ResponseDTO.Succeeded(reactivated ? "Your application was submitted again" : "Your application was submitted", new { app.Id, app.ApplicationNumber });
        }

        public async Task<ResponseDTO> MyApplications(int userId)
        {
            var me = await MyCandidateAsync(userId);
            if (me == null) return ResponseDTO.Succeeded(PerformanceCore.Ok, new List<MyInternalApplicationDto>());
            var list = await _db.JobApplications.AsNoTracking().Where(a => a.CandidateId == me.Id && a.Source == CandidateSource.Internal)
                .OrderByDescending(a => a.AppliedAt)
                .Select(a => new { a.Id, a.ApplicationNumber, a.JobOpening!.Title, a.JobOpening.ReferenceNumber, a.AppliedAt, a.Stage })
                .ToListAsync();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, list.Select(a => new MyInternalApplicationDto
            {
                Id = a.Id, ApplicationNumber = a.ApplicationNumber, JobTitle = a.Title, ReferenceNumber = a.ReferenceNumber, AppliedAt = a.AppliedAt,
                Status = a.Stage == ApplicationStage.Withdrawn ? "Withdrawn" : ApplicationStages.PublicStatus(a.Stage),
            }).ToList());
        }

        public async Task<ResponseDTO> Withdraw(int applicationId, int userId)
        {
            var me = await MyCandidateAsync(userId);
            var a = me == null ? null : await _db.JobApplications.FirstOrDefaultAsync(x => x.Id == applicationId && x.CandidateId == me.Id);
            if (a == null) return ResponseDTO.Error("Application not found");
            if (a.Stage is ApplicationStage.Hired or ApplicationStage.Rejected or ApplicationStage.Withdrawn) return ResponseDTO.Error("This application is closed");
            _rec.SetStage(a, ApplicationStage.Withdrawn, userId, "Withdrawn by the employee");
            a.WithdrawnAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Your application was withdrawn");
        }
    }
}
