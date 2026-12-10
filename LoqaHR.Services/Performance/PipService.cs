using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Performance;
using LoqaHR.Dtos.Performance;
using LoqaHR.Services.Settings;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Performance
{
    /// <summary>
    /// Performance improvement plans. The manager (or HR) drafts the plan with improvement objectives for
    /// 30, 60 or 90 days, starts it (the employee is notified and acknowledges), records follow-up reviews,
    /// and closes it: succeeded, failed, extended or cancelled. Employees whose goals or 360 score is under
    /// the company threshold are listed as candidates.
    /// </summary>
    public interface IPipService
    {
        Task<ResponseDTO> List(PerfCaller caller, PipStatus? status, string? search);
        Task<ResponseDTO> Mine(PerfCaller caller);
        Task<ResponseDTO> Get(int id, PerfCaller caller);
        Task<ResponseDTO> Save(SavePipDto dto, PerfCaller caller);
        Task<ResponseDTO> Start(int id, PerfCaller caller);
        Task<ResponseDTO> Acknowledge(AcknowledgeDto dto, PerfCaller caller);
        Task<ResponseDTO> AddReview(PipReviewInputDto dto, PerfCaller caller);
        Task<ResponseDTO> Close(ClosePipDto dto, PerfCaller caller);
        Task<ResponseDTO> Delete(int id, PerfCaller caller);
        Task<ResponseDTO> Candidates(PerfCaller caller);
    }

    public class PipService : IPipService
    {
        public static readonly int[] Durations = { 30, 60, 90 };
        private static readonly PipStatus[] Open = { PipStatus.Draft, PipStatus.Active, PipStatus.Extended };

        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;
        private readonly ITenantSettings _settings;

        public PipService(AppDbContext db, PerformanceCore core, ITenantSettings settings)
        {
            _db = db;
            _core = core;
            _settings = settings;
        }

        public async Task<ResponseDTO> List(PerfCaller caller, PipStatus? status, string? search)
        {
            var q = _db.Pips.AsNoTracking().AsQueryable();
            if (!caller.IsHr)
            {
                var team = _core.TeamIds(caller.UserId);
                q = q.Where(p => p.ManagerId == caller.UserId || team.Contains(p.UserId));
            }
            if (status.HasValue) q = q.Where(p => p.Status == status);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                var users = _db.Users.Where(u => (u.FirstName + " " + u.LastName).Contains(s) || u.UniqueId!.Contains(s)).Select(u => u.Id);
                q = q.Where(p => users.Contains(p.UserId));
            }
            var rows = await q.Include(p => p.Objectives).Include(p => p.Reviews)
                .OrderBy(p => p.Status == PipStatus.Active || p.Status == PipStatus.Extended ? 0 : p.Status == PipStatus.Draft ? 1 : 2)
                .ThenBy(p => p.EndDate).Take(1000).ToListAsync();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, await DtosAsync(rows, caller, details: false));
        }

        public async Task<ResponseDTO> Mine(PerfCaller caller)
        {
            var rows = await _db.Pips.AsNoTracking().Include(p => p.Objectives).Include(p => p.Reviews)
                .Where(p => p.UserId == caller.UserId && p.Status != PipStatus.Draft)
                .OrderByDescending(p => p.StartDate).ToListAsync();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, await DtosAsync(rows, caller, details: true));
        }

        public async Task<ResponseDTO> Get(int id, PerfCaller caller)
        {
            var p = await _db.Pips.AsNoTracking().Include(x => x.Objectives).Include(x => x.Reviews).FirstOrDefaultAsync(x => x.Id == id);
            if (p == null || !await CanSeeAsync(p, caller)) return ResponseDTO.Error("PIP not found");
            return ResponseDTO.Succeeded(PerformanceCore.Ok, (await DtosAsync(new() { p }, caller, details: true))[0]);
        }

        /// <summary>HR, the PIP's manager or the employee's manager; the employee once it started.</summary>
        private async Task<bool> CanSeeAsync(PipModel p, PerfCaller caller) =>
            (p.UserId == caller.UserId && p.Status != PipStatus.Draft) || await CanManageAsync(p, caller);

        private async Task<bool> CanManageAsync(PipModel p, PerfCaller caller) =>
            caller.IsHr || (p.UserId != caller.UserId && (p.ManagerId == caller.UserId || await _core.IsManagerOfAsync(caller.UserId, p.UserId)));

        public async Task<ResponseDTO> Save(SavePipDto dto, PerfCaller caller)
        {
            if (!await _core.CanManageAsync(caller, dto.UserId)) return ResponseDTO.Error("A PIP is made by the employee's manager or HR");
            var errors = new List<string>();
            var reason = PerformanceCore.Clean(dto.Reason, 2000);
            var start = PerformanceCore.Date(dto.StartDate);
            if (reason == null) errors.Add("Write the reason");
            if (start == null) errors.Add("Start date is required");
            if (!Durations.Contains(dto.DurationDays)) errors.Add("The duration is 30, 60 or 90 days");
            var objectives = (dto.Objectives ?? new()).Where(o => !string.IsNullOrWhiteSpace(o.Title)).ToList();
            if (objectives.Count == 0) errors.Add("Add at least one improvement objective");
            if (objectives.Count > 20) errors.Add("At most 20 objectives");
            if (start.HasValue && objectives.Any(o => o.DueDate.HasValue && (o.DueDate.Value.Date < start || o.DueDate.Value.Date > start.Value.AddDays(dto.DurationDays))))
                errors.Add("Objective due dates must be inside the PIP period");

            PipModel? p = null;
            if (dto.Id > 0)
            {
                p = await _db.Pips.Include(x => x.Objectives).FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (p == null || !await CanManageAsync(p, caller)) return ResponseDTO.Error("PIP not found");
                if (p.Status != PipStatus.Draft) return ResponseDTO.Error("A started PIP is followed with reviews, not edited");
                if (p.UserId != dto.UserId) return ResponseDTO.Error("The employee of a PIP can't change");
            }
            else if (await _db.Pips.AnyAsync(x => x.UserId == dto.UserId && Open.Contains(x.Status)))
                errors.Add("The employee already has an open PIP");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            if (p == null)
            {
                p = new PipModel
                {
                    UserId = dto.UserId, Status = PipStatus.Draft, Source = dto.Source, SourceId = dto.SourceId,
                    ManagerId = await _core.ManagerOfAsync(dto.UserId) ?? caller.UserId, CreatedBy = caller.UserId,
                };
                if (!caller.IsHr) p.ManagerId = caller.UserId;
                _db.Pips.Add(p);
            }
            p.Reason = reason!;
            p.Support = PerformanceCore.Clean(dto.Support, 2000);
            p.StartDate = start!.Value;
            p.DurationDays = dto.DurationDays;
            p.EndDate = start.Value.AddDays(dto.DurationDays);
            p.UpdatedBy = caller.UserId;

            _db.PipObjectives.RemoveRange(p.Objectives.Where(o => objectives.All(i => i.Id != o.Id)));
            var order = 0;
            foreach (var i in objectives)
            {
                var o = p.Objectives.FirstOrDefault(x => x.Id == i.Id && i.Id > 0);
                if (o == null)
                {
                    o = new PipObjectiveModel { CreatedBy = caller.UserId };
                    p.Objectives.Add(o);
                }
                o.Title = PerformanceCore.Clean(i.Title, 250)!;
                o.SuccessCriteria = PerformanceCore.Clean(i.SuccessCriteria, 1000);
                o.DueDate = i.DueDate?.Date;
                o.SortOrder = order++;
            }
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", p.Id);
        }

        public async Task<ResponseDTO> Start(int id, PerfCaller caller)
        {
            var p = await _db.Pips.Include(x => x.Objectives).FirstOrDefaultAsync(x => x.Id == id);
            if (p == null || !await CanManageAsync(p, caller)) return ResponseDTO.Error("PIP not found");
            if (p.Status != PipStatus.Draft) return ResponseDTO.Error("The PIP already started");
            if (p.Objectives.Count == 0) return ResponseDTO.Error("Add at least one improvement objective");
            p.Status = PipStatus.Active;
            if (p.StartDate < DateTime.UtcNow.Date)
            {
                p.StartDate = DateTime.UtcNow.Date;
                p.EndDate = p.StartDate.AddDays(p.DurationDays);
            }
            p.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            await _core.NotifyAsync(p.UserId, $"بدأت خطة تحسين الأداء لمدة {p.DurationDays} يوماً: اطلع عليها وأقر بها",
                $"A {p.DurationDays}-day performance improvement plan started: read and acknowledge it");
            return ResponseDTO.Succeeded("Started");
        }

        public async Task<ResponseDTO> Acknowledge(AcknowledgeDto dto, PerfCaller caller)
        {
            var p = await _db.Pips.FirstOrDefaultAsync(x => x.Id == dto.Id);
            if (p == null || p.UserId != caller.UserId || p.Status == PipStatus.Draft) return ResponseDTO.Error("PIP not found");
            if (p.AcknowledgedAt != null) return ResponseDTO.Error("Already acknowledged");
            p.AcknowledgedAt = DateTime.UtcNow;
            p.EmployeeComment = PerformanceCore.Clean(dto.Comment, 2000);
            p.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            await _core.NotifyAsync(p.ManagerId, "أقر الموظف بخطة تحسين الأداء", "The employee acknowledged the improvement plan");
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> AddReview(PipReviewInputDto dto, PerfCaller caller)
        {
            var p = await _db.Pips.Include(x => x.Objectives).FirstOrDefaultAsync(x => x.Id == dto.PipId);
            if (p == null || !await CanManageAsync(p, caller)) return ResponseDTO.Error("PIP not found");
            if (p.Status is not (PipStatus.Active or PipStatus.Extended)) return ResponseDTO.Error("Reviews are added to a running PIP");
            var notes = PerformanceCore.Clean(dto.Notes, 3000);
            var date = PerformanceCore.Date(dto.ReviewDate) ?? DateTime.UtcNow.Date;
            if (notes == null) return ResponseDTO.Error("Write the review notes");
            if (date < p.StartDate || date > DateTime.UtcNow.Date.AddDays(1)) return ResponseDTO.Error("The review date must be between the PIP start and today");
            foreach (var i in dto.Objectives ?? new())
            {
                var o = p.Objectives.FirstOrDefault(x => x.Id == i.Id);
                if (o == null) continue;
                o.Status = i.Status;
                o.Comment = PerformanceCore.Clean(i.Comment, 1000);
            }
            _db.PipReviews.Add(new PipReviewModel { Pip = p, ReviewDate = date, Rating = dto.Rating, Notes = notes, ByUserId = caller.UserId, CreatedBy = caller.UserId });
            p.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            await _core.NotifyAsync(p.UserId, "أُضيفت متابعة جديدة على خطة تحسين الأداء", "A new follow-up was added to your improvement plan");
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> Close(ClosePipDto dto, PerfCaller caller)
        {
            var p = await _db.Pips.FirstOrDefaultAsync(x => x.Id == dto.PipId);
            if (p == null || !await CanManageAsync(p, caller)) return ResponseDTO.Error("PIP not found");
            if (p.Status is not (PipStatus.Active or PipStatus.Extended)) return ResponseDTO.Error("Only a running PIP can be closed or extended");
            var note = PerformanceCore.Clean(dto.Note, 2000);
            if (note == null) return ResponseDTO.Error("Write the outcome note");
            switch (dto.Outcome)
            {
                case PipStatus.Extended:
                    if (dto.ExtendDays is not (30 or 60 or 90)) return ResponseDTO.Error("Extend by 30, 60 or 90 days");
                    p.EndDate = p.EndDate.AddDays(dto.ExtendDays.Value);
                    p.DurationDays += dto.ExtendDays.Value;
                    p.Status = PipStatus.Extended;
                    p.OutcomeNote = note;
                    break;
                case PipStatus.Succeeded or PipStatus.Failed or PipStatus.Cancelled:
                    p.Status = dto.Outcome;
                    p.OutcomeNote = note;
                    p.ClosedAt = DateTime.UtcNow;
                    p.ClosedBy = caller.UserId;
                    break;
                default:
                    return ResponseDTO.Error("The outcome is succeeded, failed, extended or cancelled");
            }
            p.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            var (ar, en) = p.Status switch
            {
                PipStatus.Extended => ($"مُددت خطة تحسين الأداء {dto.ExtendDays} يوماً", $"Your improvement plan was extended by {dto.ExtendDays} days"),
                PipStatus.Succeeded => ("اكتملت خطة تحسين الأداء بنجاح", "Your improvement plan was completed successfully"),
                PipStatus.Failed => ("انتهت خطة تحسين الأداء دون تحقيق أهدافها", "Your improvement plan ended without meeting its objectives"),
                _ => ("أُلغيت خطة تحسين الأداء", "Your improvement plan was cancelled"),
            };
            await _core.NotifyAsync(p.UserId, ar, en);
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> Delete(int id, PerfCaller caller)
        {
            var p = await _db.Pips.FirstOrDefaultAsync(x => x.Id == id);
            if (p == null || !await CanManageAsync(p, caller)) return ResponseDTO.Error("PIP not found");
            if (p.Status != PipStatus.Draft) return ResponseDTO.Error("Only a draft can be deleted: cancel a started PIP");
            _db.Pips.Remove(p);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        public async Task<ResponseDTO> Candidates(PerfCaller caller)
        {
            var threshold = (decimal)_settings.Current.Int(TenantSettingsCatalog.Keys.PipScoreThreshold);
            var since = DateTime.UtcNow.AddMonths(-12);
            var users = _db.Users.Where(u => u.Status == LoqaHR.Access.Enum.UserStatus.Active);
            if (!caller.IsHr) users = users.Where(u => u.ParentId == caller.UserId);
            var scope = users.Select(u => u.Id);
            var withPip = _db.Pips.Where(p => Open.Contains(p.Status)).Select(p => p.UserId);

            var goals = await _db.GoalPlans.AsNoTracking()
                .Where(p => p.FinalScore != null && p.FinalScore < threshold && p.RatedAt >= since && scope.Contains(p.UserId) && !withPip.Contains(p.UserId))
                .Select(p => new { p.Id, p.UserId, Score = p.FinalScore!.Value, Name = p.Cycle!.Name })
                .ToListAsync();
            var evals = await _db.EvalParticipants.AsNoTracking()
                .Where(p => p.FinalScore != null && p.FinalScore < threshold && scope.Contains(p.EmployeeId) && !withPip.Contains(p.EmployeeId)
                            && (p.Cycle!.Status == EvalCycleStatus.Closed || p.Cycle.Status == EvalCycleStatus.Published) && p.Cycle.EndDate >= since)
                .Select(p => new { p.Id, UserId = p.EmployeeId, Score = p.FinalScore!.Value, Name = p.Cycle!.Name })
                .ToListAsync();
            var people = await _core.PeopleAsync(goals.Select(g => (int?)g.UserId).Concat(evals.Select(e => (int?)e.UserId)));
            var list = goals.Select(g => new PipCandidateDto { Employee = PerformanceCore.Person(people, g.UserId), Source = PipSource.Goals, SourceId = g.Id, SourceName = g.Name, Score = g.Score })
                .Concat(evals.Select(e => new PipCandidateDto { Employee = PerformanceCore.Person(people, e.UserId), Source = PipSource.Evaluation, SourceId = e.Id, SourceName = e.Name, Score = e.Score }))
                .OrderBy(c => c.Score).ToList();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, new { threshold, candidates = list });
        }

        private async Task<List<PipDto>> DtosAsync(List<PipModel> rows, PerfCaller caller, bool details)
        {
            var people = await _core.PeopleAsync(rows.SelectMany(r => new int?[] { r.UserId, r.ManagerId }.Concat(r.Reviews.Select(v => (int?)v.ByUserId))));
            var today = DateTime.UtcNow.Date;
            var list = new List<PipDto>();
            foreach (var r in rows)
            {
                var last = r.Reviews.OrderByDescending(v => v.ReviewDate).ThenByDescending(v => v.Id).FirstOrDefault();
                list.Add(new PipDto
                {
                    Id = r.Id,
                    Employee = PerformanceCore.Person(people, r.UserId),
                    ManagerId = r.ManagerId,
                    ManagerName = PerformanceCore.Name(people, r.ManagerId),
                    Source = r.Source,
                    SourceId = r.SourceId,
                    Reason = r.Reason,
                    Support = r.Support,
                    StartDate = r.StartDate,
                    DurationDays = r.DurationDays,
                    EndDate = r.EndDate,
                    DaysLeft = Math.Max(0, (int)(r.EndDate.Date - today).TotalDays),
                    Status = r.Status,
                    AcknowledgedAt = r.AcknowledgedAt,
                    EmployeeComment = r.EmployeeComment,
                    OutcomeNote = r.OutcomeNote,
                    ClosedAt = r.ClosedAt,
                    ObjectivesCount = r.Objectives.Count,
                    ObjectivesMet = r.Objectives.Count(o => o.Status == PipObjectiveStatus.Met),
                    LastRating = last?.Rating,
                    Objectives = r.Objectives.OrderBy(o => o.SortOrder).Select(o => new PipObjectiveDto
                    {
                        Id = o.Id, Title = o.Title, SuccessCriteria = o.SuccessCriteria, DueDate = o.DueDate, Status = o.Status, Comment = o.Comment,
                    }).ToList(),
                    Reviews = details
                        ? r.Reviews.OrderByDescending(v => v.ReviewDate).ThenByDescending(v => v.Id).Select(v => new PipReviewDto
                        {
                            Id = v.Id, ReviewDate = v.ReviewDate, Rating = v.Rating, Notes = v.Notes, ByName = PerformanceCore.Name(people, v.ByUserId),
                        }).ToList()
                        : new(),
                    IsMine = r.UserId == caller.UserId,
                    CanManage = await CanManageAsync(r, caller),
                });
            }
            return list;
        }
    }
}
