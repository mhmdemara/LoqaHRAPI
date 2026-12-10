using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Talent;
using LoqaHR.Dtos.Talent;
using LoqaHR.Services.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Talent
{
    /// <summary>
    /// Talent reviews. HR creates a review (a department or everyone) and opens it: every active employee gets
    /// a line with his performance score (goals plan and / or 360 result of the chosen cycles). Managers
    /// propose performance and potential (low / medium / high) for their direct reports, HR calibrates and
    /// closes. Box = (potential − 1) × 3 + performance: 9 = high performance, high potential.
    /// </summary>
    public interface ITalentReviewService
    {
        Task<ResponseDTO> Reviews(PerfCaller caller);
        Task<ResponseDTO> SaveReview(SaveTalentReviewDto dto, int userId);
        Task<ResponseDTO> SetStatus(TalentReviewStatusDto dto, int userId);
        Task<ResponseDTO> DeleteReview(int id);
        Task<ResponseDTO> Grid(int reviewId, PerfCaller caller);
        Task<ResponseDTO> ManagerInput(ManagerInputDto dto, PerfCaller caller);
        Task<ResponseDTO> Calibrate(CalibrateDto dto, PerfCaller caller);
        Task<ResponseDTO> KeyTalent(PerfCaller caller);
    }

    public class TalentReviewService : ITalentReviewService
    {
        public const string Ok = "Done";
        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;

        public TalentReviewService(AppDbContext db, PerformanceCore core)
        {
            _db = db;
            _core = core;
        }

        public static int? BoxOf(TalentLevel? performance, TalentLevel? potential) =>
            performance.HasValue && potential.HasValue ? ((int)potential.Value - 1) * 3 + (int)performance.Value : null;

        public static TalentLevel? Band(decimal? score, decimal low, decimal high) =>
            score == null ? null : score < low ? TalentLevel.Low : score < high ? TalentLevel.Medium : TalentLevel.High;

        // ================================================================== reviews

        public async Task<ResponseDTO> Reviews(PerfCaller caller)
        {
            var q = _db.TalentReviews.AsNoTracking().AsQueryable();
            if (!caller.IsHr)
                q = q.Where(r => r.Status != TalentReviewStatus.Draft && _db.TalentReviewEntries.Any(e => e.ReviewId == r.Id && e.ManagerId == caller.UserId));
            var reviews = await q.OrderByDescending(r => r.Id).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await ReviewDtosAsync(reviews, caller));
        }

        private async Task<List<TalentReviewDto>> ReviewDtosAsync(List<TalentReviewModel> reviews, PerfCaller caller)
        {
            var ids = reviews.Select(r => r.Id).ToList();
            var stats = await _db.TalentReviewEntries.AsNoTracking().Where(e => ids.Contains(e.ReviewId))
                .GroupBy(e => e.ReviewId)
                .Select(g => new
                {
                    g.Key,
                    N = g.Count(),
                    Mgr = g.Count(e => e.ManagerSubmittedAt != null),
                    Cal = g.Count(e => e.FinalPerformance != null && e.FinalPotential != null),
                    Mine = g.Count(e => e.ManagerId == caller.UserId),
                    MineDone = g.Count(e => e.ManagerId == caller.UserId && e.ManagerSubmittedAt != null),
                })
                .ToDictionaryAsync(x => x.Key);
            var goalIds = reviews.Where(r => r.GoalCycleId.HasValue).Select(r => r.GoalCycleId!.Value).ToList();
            var evalIds = reviews.Where(r => r.EvalCycleId.HasValue).Select(r => r.EvalCycleId!.Value).ToList();
            var goals = await _db.GoalCycles.AsNoTracking().Where(c => goalIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name);
            var evals = await _db.EvalCycles.AsNoTracking().Where(c => evalIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name);
            return reviews.Select(r =>
            {
                stats.TryGetValue(r.Id, out var s);
                return new TalentReviewDto
                {
                    Id = r.Id, Name = r.Name, Description = r.Description, DepartmentCode = r.DepartmentCode,
                    GoalCycleId = r.GoalCycleId, GoalCycleName = r.GoalCycleId.HasValue ? goals.GetValueOrDefault(r.GoalCycleId.Value) : null,
                    EvalCycleId = r.EvalCycleId, EvalCycleName = r.EvalCycleId.HasValue ? evals.GetValueOrDefault(r.EvalCycleId.Value) : null,
                    LowThreshold = r.LowThreshold, HighThreshold = r.HighThreshold, Status = r.Status, CreatedAt = r.CreatedAt, ClosedAt = r.ClosedAt,
                    Employees = s?.N ?? 0, ManagerDone = s?.Mgr ?? 0, Calibrated = s?.Cal ?? 0, MyTeam = s?.Mine ?? 0, MyTeamDone = s?.MineDone ?? 0,
                };
            }).ToList();
        }

        public async Task<ResponseDTO> SaveReview(SaveTalentReviewDto dto, int userId)
        {
            var errors = new List<string>();
            var name = PerformanceCore.Clean(dto.Name, 150);
            if (name == null) errors.Add("Name is required");
            if (dto.LowThreshold is < 0 or > 100 || dto.HighThreshold is < 0 or > 100 || dto.LowThreshold >= dto.HighThreshold)
                errors.Add("Thresholds are 0 to 100, low under high");
            if (dto.GoalCycleId.HasValue && !await _db.GoalCycles.AnyAsync(c => c.Id == dto.GoalCycleId)) errors.Add("Goal cycle not found");
            if (dto.EvalCycleId.HasValue && !await _db.EvalCycles.AnyAsync(c => c.Id == dto.EvalCycleId)) errors.Add("360 cycle not found");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            TalentReviewModel r;
            if (dto.Id > 0)
            {
                var found = await _db.TalentReviews.FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Review not found");
                if (found.Status != TalentReviewStatus.Draft) return ResponseDTO.Error("Only a draft review can be changed");
                r = found;
            }
            else
            {
                r = new TalentReviewModel { CreatedBy = userId };
                _db.TalentReviews.Add(r);
            }
            r.Name = name!;
            r.Description = PerformanceCore.Clean(dto.Description, 1000);
            r.DepartmentCode = PerformanceCore.Clean(dto.DepartmentCode, 50);
            r.GoalCycleId = dto.GoalCycleId;
            r.EvalCycleId = dto.EvalCycleId;
            r.LowThreshold = dto.LowThreshold;
            r.HighThreshold = dto.HighThreshold;
            r.UpdatedBy = userId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", r.Id);
        }

        /// <summary>Draft → ManagerInput (creates the lines) → Calibration → Closed; one step back is allowed before closing.</summary>
        public async Task<ResponseDTO> SetStatus(TalentReviewStatusDto dto, int userId)
        {
            var r = await _db.TalentReviews.FirstOrDefaultAsync(x => x.Id == dto.Id);
            if (r == null) return ResponseDTO.Error("Review not found");
            var step = (int)dto.Status - (int)r.Status;
            if (r.Status == TalentReviewStatus.Closed || step is not (1 or -1) || (dto.Status == TalentReviewStatus.Draft && step == -1))
                return ResponseDTO.Error($"The review is {r.Status}: it can't move to {dto.Status}");

            if (dto.Status == TalentReviewStatus.ManagerInput && !await _db.TalentReviewEntries.AnyAsync(e => e.ReviewId == r.Id))
            {
                var n = await CreateEntriesAsync(r, userId);
                if (n == 0) return ResponseDTO.Error("No active employees in this review");
            }
            if (dto.Status == TalentReviewStatus.Closed)
            {
                // the manager's ratings stand where HR did not calibrate
                var entries = await _db.TalentReviewEntries.Where(e => e.ReviewId == r.Id).ToListAsync();
                foreach (var e in entries)
                {
                    e.FinalPerformance ??= e.ManagerPerformance;
                    e.FinalPotential ??= e.ManagerPotential;
                }
                r.ClosedAt = DateTime.UtcNow;
            }
            r.Status = dto.Status;
            r.UpdatedBy = userId;
            await _db.SaveChangesAsync();

            if (dto.Status == TalentReviewStatus.ManagerInput)
                foreach (var m in await _db.TalentReviewEntries.Where(e => e.ReviewId == r.Id && e.ManagerId != null).Select(e => e.ManagerId).Distinct().ToListAsync())
                    await _core.NotifyAsync(m, $"مراجعة المواهب \"{r.Name}\": قيّم أداء وإمكانات فريقك", $"Talent review \"{r.Name}\": rate your team's performance and potential");
            return ResponseDTO.Succeeded("Saved");
        }

        private async Task<int> CreateEntriesAsync(TalentReviewModel r, int userId)
        {
            var users = _db.Users.AsNoTracking().Where(u => u.Status == LoqaHR.Access.Enum.UserStatus.Active);
            if (!string.IsNullOrWhiteSpace(r.DepartmentCode)) users = users.Where(u => u.DepartmentCode == r.DepartmentCode);
            var people = await users.Select(u => new { u.Id, u.ParentId }).ToListAsync();
            var ids = people.Select(p => p.Id).ToList();
            var goals = r.GoalCycleId.HasValue
                ? await _db.GoalPlans.AsNoTracking().Where(p => p.CycleId == r.GoalCycleId && ids.Contains(p.UserId) && p.FinalScore != null)
                    .ToDictionaryAsync(p => p.UserId, p => p.FinalScore!.Value)
                : new Dictionary<int, decimal>();
            var evals = r.EvalCycleId.HasValue
                ? (await _db.EvalParticipants.AsNoTracking().Where(p => p.CycleId == r.EvalCycleId && ids.Contains(p.EmployeeId) && p.FinalScore != null)
                    .Select(p => new { p.EmployeeId, Score = p.FinalScore!.Value }).ToListAsync())
                    .GroupBy(x => x.EmployeeId).ToDictionary(g => g.Key, g => g.Max(x => x.Score))
                : new Dictionary<int, decimal>();
            foreach (var p in people)
            {
                decimal? score = (goals.TryGetValue(p.Id, out var g), evals.TryGetValue(p.Id, out var e)) switch
                {
                    (true, true) => decimal.Round((g + e) / 2, 2),
                    (true, false) => g,
                    (false, true) => e,
                    _ => null,
                };
                _db.TalentReviewEntries.Add(new TalentReviewEntryModel { Review = r, UserId = p.Id, ManagerId = p.ParentId, PerformanceScore = score, CreatedBy = userId });
            }
            return people.Count;
        }

        public async Task<ResponseDTO> DeleteReview(int id)
        {
            var r = await _db.TalentReviews.FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return ResponseDTO.Error("Review not found");
            if (r.Status == TalentReviewStatus.Closed) return ResponseDTO.Error("A closed review is kept as history");
            _db.TalentReviews.Remove(r);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================== grid and ratings

        public async Task<ResponseDTO> Grid(int reviewId, PerfCaller caller)
        {
            var r = await _db.TalentReviews.AsNoTracking().FirstOrDefaultAsync(x => x.Id == reviewId);
            if (r == null || (!caller.IsHr && r.Status == TalentReviewStatus.Draft)) return ResponseDTO.Error("Review not found");
            var q = _db.TalentReviewEntries.AsNoTracking().Where(e => e.ReviewId == reviewId);
            if (!caller.IsHr) q = q.Where(e => e.ManagerId == caller.UserId);
            var rows = await q.ToListAsync();
            if (!caller.IsHr && rows.Count == 0) return ResponseDTO.Error("Review not found");
            var people = await _core.PeopleAsync(rows.SelectMany(e => new int?[] { e.UserId, e.ManagerId }));
            var dto = new TalentGridDto { Review = (await ReviewDtosAsync(new() { r }, caller))[0], IsHr = caller.IsHr };
            dto.Entries = rows.Select(e => new TalentEntryDto
            {
                Id = e.Id, Employee = PerformanceCore.Person(people, e.UserId), ManagerName = PerformanceCore.Name(people, e.ManagerId),
                PerformanceScore = e.PerformanceScore, SuggestedPerformance = Band(e.PerformanceScore, r.LowThreshold, r.HighThreshold),
                ManagerPerformance = e.ManagerPerformance, ManagerPotential = e.ManagerPotential, ManagerNote = e.ManagerNote, ManagerSubmittedAt = e.ManagerSubmittedAt,
                FinalPerformance = e.FinalPerformance, FinalPotential = e.FinalPotential, CalibrationNote = caller.IsHr || r.Status == TalentReviewStatus.Closed ? e.CalibrationNote : null,
                RiskOfLoss = e.RiskOfLoss, ImpactOfLoss = e.ImpactOfLoss, IsKeyTalent = e.IsKeyTalent,
                Box = BoxOf(e.FinalPerformance ?? e.ManagerPerformance, e.FinalPotential ?? e.ManagerPotential),
                CanManagerEdit = e.ManagerId == caller.UserId && r.Status == TalentReviewStatus.ManagerInput,
                CanCalibrate = caller.IsHr && r.Status is TalentReviewStatus.ManagerInput or TalentReviewStatus.Calibration,
            }).OrderByDescending(e => e.Box ?? 0).ThenBy(e => e.Employee.Name).ToList();
            foreach (var e in dto.Entries.Where(e => e.Box.HasValue)) dto.BoxCounts[e.Box!.Value]++;
            return ResponseDTO.Succeeded(Ok, dto);
        }

        public async Task<ResponseDTO> ManagerInput(ManagerInputDto dto, PerfCaller caller)
        {
            var e = await _db.TalentReviewEntries.Include(x => x.Review).FirstOrDefaultAsync(x => x.Id == dto.EntryId);
            if (e == null || e.ManagerId != caller.UserId) return ResponseDTO.Error("Employee not found in your team");
            if (e.Review!.Status != TalentReviewStatus.ManagerInput) return ResponseDTO.Error("Managers' input is closed");
            if (!Valid(dto.Performance) || !Valid(dto.Potential)) return ResponseDTO.Error("Ratings are low, medium or high");
            e.ManagerPerformance = dto.Performance;
            e.ManagerPotential = dto.Potential;
            e.RiskOfLoss = dto.RiskOfLoss;
            e.ImpactOfLoss = dto.ImpactOfLoss;
            e.ManagerNote = PerformanceCore.Clean(dto.Note, 1000);
            e.ManagerSubmittedAt = DateTime.UtcNow;
            e.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", BoxOf(e.ManagerPerformance, e.ManagerPotential));
        }

        public async Task<ResponseDTO> Calibrate(CalibrateDto dto, PerfCaller caller)
        {
            if (!caller.IsHr) return ResponseDTO.Error("Calibration is done by HR");
            var e = await _db.TalentReviewEntries.Include(x => x.Review).FirstOrDefaultAsync(x => x.Id == dto.EntryId);
            if (e == null) return ResponseDTO.Error("Entry not found");
            if (e.Review!.Status is not (TalentReviewStatus.ManagerInput or TalentReviewStatus.Calibration)) return ResponseDTO.Error($"The review is {e.Review.Status}");
            if (!Valid(dto.Performance) || !Valid(dto.Potential)) return ResponseDTO.Error("Ratings are low, medium or high");
            e.FinalPerformance = dto.Performance;
            e.FinalPotential = dto.Potential;
            e.RiskOfLoss = dto.RiskOfLoss;
            e.ImpactOfLoss = dto.ImpactOfLoss;
            e.IsKeyTalent = dto.IsKeyTalent;
            e.CalibrationNote = PerformanceCore.Clean(dto.Note, 1000);
            e.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", BoxOf(e.FinalPerformance, e.FinalPotential));
        }

        private static bool Valid(TalentLevel l) => l is TalentLevel.Low or TalentLevel.Medium or TalentLevel.High;

        // ================================================================== key talent

        /// <summary>Latest closed review line of each employee (my team; HR everyone).</summary>
        public static async Task<Dictionary<int, (TalentReviewEntryModel Entry, TalentReviewModel Review)>> LatestAsync(AppDbContext db, List<int>? userIds)
        {
            var q = db.TalentReviewEntries.AsNoTracking().Include(e => e.Review).Where(e => e.Review!.Status == TalentReviewStatus.Closed);
            if (userIds != null) q = q.Where(e => userIds.Contains(e.UserId));
            var rows = await q.ToListAsync();
            return rows.GroupBy(e => e.UserId)
                .ToDictionary(g => g.Key, g =>
                {
                    var last = g.OrderByDescending(e => e.Review!.ClosedAt).ThenByDescending(e => e.ReviewId).First();
                    return (last, last.Review!);
                });
        }

        public async Task<ResponseDTO> KeyTalent(PerfCaller caller)
        {
            var scope = caller.IsHr ? null : await _core.TeamIds(caller.UserId).ToListAsync();
            var latest = await LatestAsync(_db, scope);
            var picked = latest.Values
                .Select(v => (v.Entry, v.Review, Box: BoxOf(v.Entry.FinalPerformance, v.Entry.FinalPotential)))
                .Where(x => x.Entry.IsKeyTalent || x.Box is 6 or 8 or 9)
                .ToList();
            var userIds = picked.Select(p => p.Entry.UserId).ToList();
            var people = await _core.PeopleAsync(userIds.Select(u => (int?)u));
            var successorFor = await _db.Successors.AsNoTracking().Where(s => userIds.Contains(s.UserId) && s.Status == SuccessorStatus.Approved && s.Position!.IsActive)
                .Select(s => new { s.UserId, s.Position!.JobPosition!.Title }).ToListAsync();
            var list = picked.Select(p => new KeyTalentDto
            {
                Employee = PerformanceCore.Person(people, p.Entry.UserId), ReviewId = p.Review.Id, ReviewName = p.Review.Name, ReviewDate = p.Review.ClosedAt,
                Box = p.Box ?? 0, Performance = p.Entry.FinalPerformance, Potential = p.Entry.FinalPotential, RiskOfLoss = p.Entry.RiskOfLoss,
                ImpactOfLoss = p.Entry.ImpactOfLoss, IsKeyTalent = p.Entry.IsKeyTalent, Note = caller.IsHr ? p.Entry.CalibrationNote : null,
                SuccessorFor = successorFor.Where(s => s.UserId == p.Entry.UserId).Select(s => s.Title).ToList(),
            })
            .OrderByDescending(k => (int)(k.RiskOfLoss ?? 0) * (int)(k.ImpactOfLoss ?? 0)).ThenByDescending(k => k.Box).ThenBy(k => k.Employee.Name)
            .ToList();
            return ResponseDTO.Succeeded(Ok, list);
        }
    }
}
