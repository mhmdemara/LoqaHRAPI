using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Talent;
using LoqaHR.Dtos.Performance;
using LoqaHR.Dtos.Talent;
using LoqaHR.Services.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Talent
{
    /// <summary>
    /// Succession planning: HR marks critical job positions and approves successors; a manager can see the
    /// positions held by his team and propose successors from his team. Coverage = an approved successor
    /// who is ready now. Competency fit compares the successor's levels with the position's profile.
    /// </summary>
    public interface ISuccessionService
    {
        Task<ResponseDTO> Summary(PerfCaller caller);
        Task<ResponseDTO> SavePosition(SaveCriticalPositionDto dto, int userId);
        Task<ResponseDTO> DeletePosition(int id);
        Task<ResponseDTO> Nominate(NominateDto dto, PerfCaller caller);
        Task<ResponseDTO> Approve(int successorId, PerfCaller caller);
        Task<ResponseDTO> RemoveSuccessor(int successorId, PerfCaller caller);
        Task<ResponseDTO> Suggestions(int positionId, PerfCaller caller);
    }

    public class SuccessionService : ISuccessionService
    {
        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;

        public SuccessionService(AppDbContext db, PerformanceCore core)
        {
            _db = db;
            _core = core;
        }

        /// <summary>% of the job's required competencies the employee reaches (null when the job has no profile).</summary>
        public static async Task<Dictionary<int, decimal?>> FitAsync(AppDbContext db, int jobPositionId, List<int> userIds)
        {
            var required = await db.JobCompetencies.AsNoTracking().Where(j => j.JobPositionId == jobPositionId)
                .ToDictionaryAsync(j => j.CompetencyId, j => j.RequiredLevel);
            if (required.Count == 0) return userIds.ToDictionary(u => u, _ => (decimal?)null);
            var ids = required.Keys.ToList();
            var levels = await db.EmployeeCompetencies.AsNoTracking().Where(e => userIds.Contains(e.UserId) && ids.Contains(e.CompetencyId))
                .Select(e => new { e.UserId, e.CompetencyId, e.Level }).ToListAsync();
            return userIds.ToDictionary(u => u, u =>
            {
                var met = levels.Count(l => l.UserId == u && l.Level >= required[l.CompetencyId]);
                return (decimal?)decimal.Round(met * 100m / required.Count, 0);
            });
        }

        public async Task<ResponseDTO> Summary(PerfCaller caller)
        {
            var team = caller.IsHr ? null : await _core.TeamIds(caller.UserId).ToListAsync();
            var q = _db.CriticalPositions.AsNoTracking().Include(p => p.JobPosition!).ThenInclude(j => j.Department).Include(p => p.Successors).AsQueryable();
            if (!caller.IsHr)
                q = q.Where(p => p.IsActive && ((p.IncumbentUserId != null && (p.IncumbentUserId == caller.UserId || team!.Contains(p.IncumbentUserId.Value)))
                                                 || p.Successors.Any(s => team!.Contains(s.UserId))));
            var positions = await q.OrderByDescending(p => p.Criticality).ThenBy(p => p.JobPosition!.Title).ToListAsync();

            var userIds = positions.SelectMany(p => p.Successors.Select(s => s.UserId)).Distinct().ToList();
            var people = await _core.PeopleAsync(positions.SelectMany(p => p.Successors.SelectMany(s => new int?[] { s.UserId, s.NominatedBy }).Append(p.IncumbentUserId)));
            var latest = await TalentReviewService.LatestAsync(_db, userIds);
            var items = new List<CriticalPositionDto>();
            foreach (var p in positions)
            {
                var fit = await FitAsync(_db, p.JobPositionId, p.Successors.Select(s => s.UserId).ToList());
                var successors = p.Successors
                    .Where(s => caller.IsHr || s.Status == SuccessorStatus.Approved || team!.Contains(s.UserId) || s.NominatedBy == caller.UserId)
                    .Select(s => new SuccessorDto
                    {
                        Id = s.Id, Employee = PerformanceCore.Person(people, s.UserId), Readiness = s.Readiness, Status = s.Status, Notes = s.Notes,
                        NominatedByName = PerformanceCore.Name(people, s.NominatedBy), CompetencyFit = fit.GetValueOrDefault(s.UserId),
                        Box = latest.TryGetValue(s.UserId, out var l) ? TalentReviewService.BoxOf(l.Entry.FinalPerformance, l.Entry.FinalPotential) : null,
                        CanRemove = caller.IsHr || (s.Status == SuccessorStatus.Proposed && s.NominatedBy == caller.UserId),
                    })
                    .OrderBy(s => s.Status == SuccessorStatus.Approved ? 0 : 1).ThenBy(s => s.Readiness).ThenBy(s => s.Employee.Name).ToList();
                var approved = p.Successors.Where(s => s.Status == SuccessorStatus.Approved).ToList();
                items.Add(new CriticalPositionDto
                {
                    Id = p.Id, JobPositionId = p.JobPositionId, JobTitle = p.JobPosition?.Title ?? "", DepartmentName = p.JobPosition?.Department?.Name,
                    IncumbentUserId = p.IncumbentUserId, IncumbentName = PerformanceCore.Name(people, p.IncumbentUserId), Criticality = p.Criticality,
                    VacancyRisk = p.VacancyRisk, Notes = caller.IsHr ? p.Notes : null, IsActive = p.IsActive, Successors = successors,
                    ReadyNow = approved.Count(s => s.Readiness == SuccessorReadiness.ReadyNow),
                    ReadySoon = approved.Count(s => s.Readiness == SuccessorReadiness.OneYear),
                    IsCovered = approved.Any(s => s.Readiness == SuccessorReadiness.ReadyNow),
                });
            }
            var active = items.Where(i => i.IsActive).ToList();
            var dto = new SuccessionSummaryDto
            {
                Positions = active.Count,
                Covered = active.Count(i => i.IsCovered),
                Coverage = active.Count == 0 ? 0 : decimal.Round(active.Count(i => i.IsCovered) * 100m / active.Count, 0),
                WithoutSuccessor = active.Count(i => !positions.First(p => p.Id == i.Id).Successors.Any(s => s.Status == SuccessorStatus.Approved)),
                ProposedToApprove = caller.IsHr ? positions.Sum(p => p.Successors.Count(s => s.Status == SuccessorStatus.Proposed)) : 0,
                Items = items,
            };
            return ResponseDTO.Succeeded(PerformanceCore.Ok, dto);
        }

        public async Task<ResponseDTO> SavePosition(SaveCriticalPositionDto dto, int userId)
        {
            var errors = new List<string>();
            if (!await _db.JobPositions.AnyAsync(j => j.Id == dto.JobPositionId)) errors.Add("Job position not found");
            if (dto.IncumbentUserId.HasValue && !await _db.Users.AnyAsync(u => u.Id == dto.IncumbentUserId)) errors.Add("Incumbent not found");
            if (!Enum.IsDefined(dto.Criticality) || !Enum.IsDefined(dto.VacancyRisk)) errors.Add("Invalid criticality or risk");
            if (await _db.CriticalPositions.AnyAsync(p => p.Id != dto.Id && p.JobPositionId == dto.JobPositionId && p.IncumbentUserId == dto.IncumbentUserId))
                errors.Add("This position is already in the succession plan");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            CriticalPositionModel p;
            if (dto.Id > 0)
            {
                var found = await _db.CriticalPositions.FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Position not found");
                p = found;
            }
            else
            {
                p = new CriticalPositionModel { CreatedBy = userId };
                _db.CriticalPositions.Add(p);
            }
            p.JobPositionId = dto.JobPositionId;
            p.IncumbentUserId = dto.IncumbentUserId;
            p.Criticality = dto.Criticality;
            p.VacancyRisk = dto.VacancyRisk;
            p.Notes = PerformanceCore.Clean(dto.Notes, 1000);
            p.IsActive = dto.IsActive;
            p.UpdatedBy = userId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", p.Id);
        }

        public async Task<ResponseDTO> DeletePosition(int id)
        {
            var p = await _db.CriticalPositions.FirstOrDefaultAsync(x => x.Id == id);
            if (p == null) return ResponseDTO.Error("Position not found");
            _db.CriticalPositions.Remove(p);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        public async Task<ResponseDTO> Nominate(NominateDto dto, PerfCaller caller)
        {
            var p = await _db.CriticalPositions.Include(x => x.JobPosition).FirstOrDefaultAsync(x => x.Id == dto.PositionId && x.IsActive);
            if (p == null) return ResponseDTO.Error("Position not found");
            if (!Enum.IsDefined(dto.Readiness)) return ResponseDTO.Error("Invalid readiness");
            if (!await _core.CanManageAsync(caller, dto.UserId)) return ResponseDTO.Error("You can nominate employees of your team only");
            if (dto.UserId == p.IncumbentUserId) return ResponseDTO.Error("The incumbent can't be his own successor");
            if (await _db.Successors.AnyAsync(s => s.PositionId == p.Id && s.UserId == dto.UserId)) return ResponseDTO.Error("Already a successor for this position");
            var s = new SuccessorModel
            {
                PositionId = p.Id, UserId = dto.UserId, Readiness = dto.Readiness, Notes = PerformanceCore.Clean(dto.Notes, 1000),
                NominatedBy = caller.UserId, CreatedBy = caller.UserId,
                Status = caller.IsHr ? SuccessorStatus.Approved : SuccessorStatus.Proposed,
                ApprovedBy = caller.IsHr ? caller.UserId : null, ApprovedAt = caller.IsHr ? DateTime.UtcNow : null,
            };
            _db.Successors.Add(s);
            await _db.SaveChangesAsync();
            if (s.Status == SuccessorStatus.Approved)
                await _core.NotifyAsync(s.UserId, $"تم ترشيحك كخليفة لوظيفة {p.JobPosition?.Title}", $"You were named a successor for {p.JobPosition?.Title}");
            return ResponseDTO.Succeeded("Saved", s.Id);
        }

        public async Task<ResponseDTO> Approve(int successorId, PerfCaller caller)
        {
            if (!caller.IsHr) return ResponseDTO.Error("Successors are approved by HR");
            var s = await _db.Successors.Include(x => x.Position!).ThenInclude(p => p.JobPosition).FirstOrDefaultAsync(x => x.Id == successorId);
            if (s == null) return ResponseDTO.Error("Successor not found");
            if (s.Status == SuccessorStatus.Approved) return ResponseDTO.Error("Already approved");
            s.Status = SuccessorStatus.Approved;
            s.ApprovedBy = caller.UserId;
            s.ApprovedAt = DateTime.UtcNow;
            s.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            var title = s.Position?.JobPosition?.Title;
            await _core.NotifyAsync(s.UserId, $"تم ترشيحك كخليفة لوظيفة {title}", $"You were named a successor for {title}");
            if (s.NominatedBy != caller.UserId)
                await _core.NotifyAsync(s.NominatedBy, $"تم اعتماد ترشيحك لخلافة وظيفة {title}", $"Your successor nomination for {title} was approved");
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> RemoveSuccessor(int successorId, PerfCaller caller)
        {
            var s = await _db.Successors.FirstOrDefaultAsync(x => x.Id == successorId);
            if (s == null) return ResponseDTO.Error("Successor not found");
            if (!caller.IsHr && !(s.Status == SuccessorStatus.Proposed && s.NominatedBy == caller.UserId))
                return ResponseDTO.Error("You can remove only your own proposals");
            _db.Successors.Remove(s);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        /// <summary>Top candidates for a position: competency fit and latest talent box (manager: his team only).</summary>
        public async Task<ResponseDTO> Suggestions(int positionId, PerfCaller caller)
        {
            var p = await _db.CriticalPositions.AsNoTracking().Include(x => x.Successors).FirstOrDefaultAsync(x => x.Id == positionId);
            if (p == null) return ResponseDTO.Error("Position not found");
            var taken = p.Successors.Select(s => s.UserId).Append(p.IncumbentUserId ?? 0).ToHashSet();
            var users = _db.Users.AsNoTracking().Where(u => u.Status == LoqaHR.Access.Enum.UserStatus.Active);
            if (!caller.IsHr) users = users.Where(u => u.ParentId == caller.UserId);
            var ids = (await users.Select(u => u.Id).ToListAsync()).Where(id => !taken.Contains(id)).ToList();
            var fit = await FitAsync(_db, p.JobPositionId, ids);
            var latest = await TalentReviewService.LatestAsync(_db, ids);
            var ranked = ids.Select(id => new
            {
                id,
                Fit = fit.GetValueOrDefault(id),
                Box = latest.TryGetValue(id, out var l) ? TalentReviewService.BoxOf(l.Entry.FinalPerformance, l.Entry.FinalPotential) : null,
            })
            .Where(x => x.Fit > 0 || x.Box is >= 5)
            .OrderByDescending(x => (x.Box ?? 0) * 10 + (x.Fit ?? 0) / 10)
            .Take(10).ToList();
            var people = await _core.PeopleAsync(ranked.Select(r => (int?)r.id));
            return ResponseDTO.Succeeded(PerformanceCore.Ok, ranked.Select(r => new SuccessorSuggestionDto
            {
                Employee = PerformanceCore.Person(people, r.id), Box = r.Box, CompetencyFit = r.Fit,
            }).ToList());
        }
    }
}
