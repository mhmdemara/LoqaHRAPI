using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Performance;
using LoqaHR.Dtos.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Performance
{
    /// <summary>
    /// Individual development plans: the employee (or his manager) lists the competencies to grow — usually
    /// the gaps against his job — with activities (course, assignment, mentoring…) and due dates; the manager
    /// approves it; activities are then tracked until the plan is completed.
    /// </summary>
    public interface IIdpService
    {
        Task<ResponseDTO> Mine(PerfCaller caller);
        Task<ResponseDTO> Team(PerfCaller caller, IdpStatus? status, string? search);
        Task<ResponseDTO> Get(int id, PerfCaller caller);
        Task<ResponseDTO> Save(SaveIdpDto dto, PerfCaller caller);
        Task<ResponseDTO> Submit(int id, PerfCaller caller);
        Task<ResponseDTO> Decide(IdpDecisionDto dto, PerfCaller caller);
        Task<ResponseDTO> UpdateItem(IdpItemProgressDto dto, PerfCaller caller);
        Task<ResponseDTO> Cancel(int id, PerfCaller caller);
        Task<ResponseDTO> Delete(int id, PerfCaller caller);
    }

    public class IdpService : IIdpService
    {
        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;

        public IdpService(AppDbContext db, PerformanceCore core)
        {
            _db = db;
            _core = core;
        }

        public async Task<ResponseDTO> Mine(PerfCaller caller)
        {
            var rows = await _db.Idps.AsNoTracking().Include(i => i.Items).Where(i => i.UserId == caller.UserId)
                .OrderByDescending(i => i.StartDate).ToListAsync();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, await DtosAsync(rows, caller));
        }

        public async Task<ResponseDTO> Team(PerfCaller caller, IdpStatus? status, string? search)
        {
            var q = _db.Idps.AsNoTracking().Where(i => i.UserId != caller.UserId);
            if (!caller.IsHr)
            {
                var team = _core.TeamIds(caller.UserId);
                q = q.Where(i => team.Contains(i.UserId));
            }
            // a draft is the employee's until he sends it (unless the manager made it)
            q = q.Where(i => i.Status != IdpStatus.Draft || i.CreatedBy == caller.UserId);
            if (status.HasValue) q = q.Where(i => i.Status == status);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                var users = _db.Users.Where(u => (u.FirstName + " " + u.LastName).Contains(s) || u.UniqueId!.Contains(s)).Select(u => u.Id);
                q = q.Where(i => users.Contains(i.UserId));
            }
            var rows = await q.Include(i => i.Items)
                .OrderBy(i => i.Status == IdpStatus.Submitted ? 0 : i.Status == IdpStatus.Approved ? 1 : 2)
                .ThenByDescending(i => i.StartDate).Take(1000).ToListAsync();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, await DtosAsync(rows, caller));
        }

        public async Task<ResponseDTO> Get(int id, PerfCaller caller)
        {
            var row = await _db.Idps.AsNoTracking().Include(i => i.Items).FirstOrDefaultAsync(i => i.Id == id);
            if (row == null || !await _core.CanSeeAsync(caller, row.UserId)) return ResponseDTO.Error("Plan not found");
            return ResponseDTO.Succeeded(PerformanceCore.Ok, (await DtosAsync(new() { row }, caller))[0]);
        }

        /// <summary>The employee while it is a draft or returned; the manager / HR until it is completed.</summary>
        private async Task<bool> CanEditAsync(IdpModel row, PerfCaller caller) =>
            row.Status is not (IdpStatus.Completed or IdpStatus.Cancelled)
            && (await _core.CanManageAsync(caller, row.UserId)
                || (row.UserId == caller.UserId && row.Status is IdpStatus.Draft or IdpStatus.Returned));

        public async Task<ResponseDTO> Save(SaveIdpDto dto, PerfCaller caller)
        {
            var userId = dto.UserId ?? caller.UserId;
            if (!await _core.CanSeeAsync(caller, userId)) return ResponseDTO.Error("Employee not found");
            if (userId != caller.UserId && !await _core.CanManageAsync(caller, userId)) return ResponseDTO.Error("Employee not found");

            var errors = new List<string>();
            var title = PerformanceCore.Clean(dto.Title, 150);
            var start = PerformanceCore.Date(dto.StartDate);
            var end = PerformanceCore.Date(dto.EndDate);
            if (title == null) errors.Add("Title is required");
            if (start == null || end == null) errors.Add("Start and end dates are required");
            else if (end <= start) errors.Add("The end date must be after the start date");
            else if ((end.Value - start.Value).TotalDays > 3 * 366) errors.Add("A plan is at most 3 years");
            var items = (dto.Items ?? new()).Where(i => !string.IsNullOrWhiteSpace(i.Title)).ToList();
            if (items.Count == 0) errors.Add("Add at least one development activity");
            if (items.Count > 30) errors.Add("At most 30 activities");
            if (items.Any(i => i.TargetLevel is < 1 or > CompetencyFrameworkService.MaxLevel || i.CurrentLevel is < 0 or > CompetencyFrameworkService.MaxLevel))
                errors.Add($"Levels are 1 to {CompetencyFrameworkService.MaxLevel}");
            if (items.Any(i => i.TargetLevel.HasValue && i.CurrentLevel.HasValue && i.TargetLevel <= i.CurrentLevel))
                errors.Add("The target level must be above the current level");
            if (start.HasValue && end.HasValue && items.Any(i => i.DueDate.HasValue && (i.DueDate.Value.Date < start || i.DueDate.Value.Date > end)))
                errors.Add("Activity due dates must be inside the plan period");
            var compIds = items.Where(i => i.CompetencyId.HasValue).Select(i => i.CompetencyId!.Value).Distinct().ToList();
            if (await _db.EvalCompetencies.CountAsync(c => compIds.Contains(c.Id)) != compIds.Count) errors.Add("Competency not found");
            if (dto.TargetJobPositionId.HasValue && !await _db.JobPositions.AnyAsync(j => j.Id == dto.TargetJobPositionId)) errors.Add("Job position not found");
            var courseIds = items.Where(i => i.ActivityType == IdpActivityType.Course && i.CourseId.HasValue).Select(i => i.CourseId!.Value).Distinct().ToList();
            if (await _db.Courses.CountAsync(c => courseIds.Contains(c.Id)) != courseIds.Count) errors.Add("Course not found");

            IdpModel? row = null;
            if (dto.Id > 0)
            {
                row = await _db.Idps.Include(i => i.Items).FirstOrDefaultAsync(i => i.Id == dto.Id);
                if (row == null || row.UserId != userId) return ResponseDTO.Error("Plan not found");
                if (!await CanEditAsync(row, caller)) return ResponseDTO.Error("The plan is sent for approval or closed: it can't be changed now");
            }
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            if (row == null)
            {
                row = new IdpModel { UserId = userId, ManagerId = await _core.ManagerOfAsync(userId), Status = IdpStatus.Draft, CreatedBy = caller.UserId };
                _db.Idps.Add(row);
            }
            row.Title = title!;
            row.StartDate = start!.Value;
            row.EndDate = end!.Value;
            row.CareerAspiration = PerformanceCore.Clean(dto.CareerAspiration, 1000);
            row.TargetJobPositionId = dto.TargetJobPositionId;
            row.UpdatedBy = caller.UserId;
            if (row.Status == IdpStatus.Returned && row.UserId == caller.UserId) row.Status = IdpStatus.Draft;

            _db.IdpItems.RemoveRange(row.Items.Where(x => items.All(i => i.Id != x.Id)));
            var order = 0;
            foreach (var i in items)
            {
                var x = row.Items.FirstOrDefault(r => r.Id == i.Id && i.Id > 0);
                if (x == null)
                {
                    x = new IdpItemModel { CreatedBy = caller.UserId };
                    row.Items.Add(x);
                }
                x.CompetencyId = i.CompetencyId;
                x.CurrentLevel = i.CurrentLevel;
                x.TargetLevel = i.TargetLevel;
                x.ActivityType = i.ActivityType;
                x.CourseId = i.ActivityType == IdpActivityType.Course ? i.CourseId : null;
                x.Title = PerformanceCore.Clean(i.Title, 250)!;
                x.Description = PerformanceCore.Clean(i.Description, 1000);
                x.MentorId = i.ActivityType == IdpActivityType.Mentoring ? i.MentorId : null;
                x.DueDate = i.DueDate?.Date;
                x.SortOrder = order++;
            }
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", row.Id);
        }

        public async Task<ResponseDTO> Submit(int id, PerfCaller caller)
        {
            var row = await _db.Idps.Include(i => i.Items).FirstOrDefaultAsync(i => i.Id == id);
            if (row == null || row.UserId != caller.UserId) return ResponseDTO.Error("Plan not found");
            if (row.Status is not (IdpStatus.Draft or IdpStatus.Returned)) return ResponseDTO.Error("The plan is already sent");
            if (row.Items.Count == 0) return ResponseDTO.Error("Add at least one development activity");
            row.ManagerId ??= await _core.ManagerOfAsync(row.UserId);
            row.Status = IdpStatus.Submitted;
            row.SubmittedAt = DateTime.UtcNow;
            row.ReturnNote = null;
            row.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            var name = (await _core.PeopleAsync(new int?[] { row.UserId }))[row.UserId].Name;
            await _core.NotifyAsync(row.ManagerId, $"أرسل {name} خطة التطوير الفردية للاعتماد", $"{name} sent a development plan for approval");
            return ResponseDTO.Succeeded("Sent");
        }

        /// <summary>Approve or return a sent plan; the manager can also approve a plan he drafted himself.</summary>
        public async Task<ResponseDTO> Decide(IdpDecisionDto dto, PerfCaller caller)
        {
            var row = await _db.Idps.Include(i => i.Items).FirstOrDefaultAsync(i => i.Id == dto.IdpId);
            if (row == null || !await _core.CanManageAsync(caller, row.UserId)) return ResponseDTO.Error("Plan not found");
            var ownDraft = row.Status == IdpStatus.Draft && row.CreatedBy == caller.UserId;
            if (row.Status != IdpStatus.Submitted && !ownDraft) return ResponseDTO.Error("The plan is not waiting for approval");
            if (!dto.Approve && string.IsNullOrWhiteSpace(dto.Note)) return ResponseDTO.Error("Write what to change");
            if (dto.Approve && row.Items.Count == 0) return ResponseDTO.Error("Add at least one development activity");
            if (dto.Approve)
            {
                row.Status = IdpStatus.Approved;
                row.ApprovedAt = DateTime.UtcNow;
                row.ApprovedBy = caller.UserId;
                row.ReturnNote = null;
            }
            else
            {
                row.Status = IdpStatus.Returned;
                row.ReturnNote = PerformanceCore.Clean(dto.Note, 1000);
            }
            row.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            await _core.NotifyAsync(row.UserId,
                dto.Approve ? "تم اعتماد خطة التطوير الفردية" : "أُعيدت خطة التطوير الفردية للتعديل",
                dto.Approve ? "Your development plan is approved" : "Your development plan was returned for changes");
            return ResponseDTO.Succeeded(dto.Approve ? "Approved" : "Returned");
        }

        public async Task<ResponseDTO> UpdateItem(IdpItemProgressDto dto, PerfCaller caller)
        {
            var item = await _db.IdpItems.Include(i => i.Idp).ThenInclude(p => p!.Items).FirstOrDefaultAsync(i => i.Id == dto.ItemId);
            var plan = item?.Idp;
            if (plan == null || !await _core.CanSeeAsync(caller, plan.UserId)) return ResponseDTO.Error("Activity not found");
            if (plan.Status != IdpStatus.Approved) return ResponseDTO.Error("Activities are tracked after the plan is approved");
            if (dto.Progress is < 0 or > 100) return ResponseDTO.Error("Progress is 0 to 100");
            if (dto.Status == IdpItemStatus.Cancelled && !await _core.CanManageAsync(caller, plan.UserId)) return ResponseDTO.Error("Only the manager can cancel an activity");

            item!.Status = dto.Status;
            item.Progress = dto.Status == IdpItemStatus.Done ? 100 : dto.Status == IdpItemStatus.NotStarted ? 0 : dto.Progress;
            item.CompletedAt = dto.Status == IdpItemStatus.Done ? item.CompletedAt ?? DateTime.UtcNow : null;
            item.Note = PerformanceCore.Clean(dto.Note, 1000) ?? item.Note;
            item.UpdatedBy = caller.UserId;

            // every activity done or cancelled (at least one done) → the plan is completed
            var completed = plan.Items.All(i => i.Status is IdpItemStatus.Done or IdpItemStatus.Cancelled) && plan.Items.Any(i => i.Status == IdpItemStatus.Done);
            if (completed)
            {
                plan.Status = IdpStatus.Completed;
                plan.CompletedAt = DateTime.UtcNow;
            }
            plan.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            if (completed)
            {
                var name = (await _core.PeopleAsync(new int?[] { plan.UserId }))[plan.UserId].Name;
                await _core.NotifyAsync(plan.ManagerId, $"أكمل {name} خطة التطوير الفردية", $"{name} completed the development plan");
            }
            return ResponseDTO.Succeeded("Saved", new { plan.Status });
        }

        public async Task<ResponseDTO> Cancel(int id, PerfCaller caller)
        {
            var row = await _db.Idps.FirstOrDefaultAsync(i => i.Id == id);
            if (row == null || !await _core.CanManageAsync(caller, row.UserId)) return ResponseDTO.Error("Plan not found");
            if (row.Status is IdpStatus.Completed or IdpStatus.Cancelled) return ResponseDTO.Error("The plan is closed");
            row.Status = IdpStatus.Cancelled;
            row.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Cancelled");
        }

        public async Task<ResponseDTO> Delete(int id, PerfCaller caller)
        {
            var row = await _db.Idps.FirstOrDefaultAsync(i => i.Id == id);
            if (row == null || !await _core.CanSeeAsync(caller, row.UserId)) return ResponseDTO.Error("Plan not found");
            if (row.Status is not (IdpStatus.Draft or IdpStatus.Returned) || (row.UserId != caller.UserId && row.CreatedBy != caller.UserId && !caller.IsHr))
                return ResponseDTO.Error("Only a draft can be deleted");
            _db.Idps.Remove(row);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        private async Task<List<IdpDto>> DtosAsync(List<IdpModel> rows, PerfCaller caller)
        {
            var people = await _core.PeopleAsync(rows.SelectMany(r => new int?[] { r.UserId, r.ManagerId }.Concat(r.Items.Select(i => i.MentorId))));
            var compIds = rows.SelectMany(r => r.Items).Where(i => i.CompetencyId.HasValue).Select(i => i.CompetencyId!.Value).Distinct().ToList();
            var comps = await _db.EvalCompetencies.AsNoTracking().Where(c => compIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name);
            var itemCourseIds = rows.SelectMany(r => r.Items).Where(i => i.CourseId.HasValue).Select(i => i.CourseId!.Value).Distinct().ToList();
            var courses = await _db.Courses.AsNoTracking().Where(c => itemCourseIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Title);
            var jobIds = rows.Where(r => r.TargetJobPositionId.HasValue).Select(r => r.TargetJobPositionId!.Value).Distinct().ToList();
            var jobs = await _db.JobPositions.AsNoTracking().Where(j => jobIds.Contains(j.Id)).ToDictionaryAsync(j => j.Id, j => j.Title);
            var list = new List<IdpDto>();
            foreach (var r in rows)
            {
                var manage = await _core.CanManageAsync(caller, r.UserId);
                var mine = r.UserId == caller.UserId;
                var live = r.Items.Where(i => i.Status != IdpItemStatus.Cancelled).ToList();
                list.Add(new IdpDto
                {
                    Id = r.Id,
                    Employee = PerformanceCore.Person(people, r.UserId),
                    ManagerName = PerformanceCore.Name(people, r.ManagerId),
                    Title = r.Title,
                    StartDate = r.StartDate,
                    EndDate = r.EndDate,
                    CareerAspiration = r.CareerAspiration,
                    TargetJobPositionId = r.TargetJobPositionId,
                    TargetJobTitle = r.TargetJobPositionId.HasValue ? jobs.GetValueOrDefault(r.TargetJobPositionId.Value) : null,
                    Status = r.Status,
                    SubmittedAt = r.SubmittedAt,
                    ApprovedAt = r.ApprovedAt,
                    ReturnNote = r.ReturnNote,
                    CompletedAt = r.CompletedAt,
                    ItemsCount = live.Count,
                    ItemsDone = live.Count(i => i.Status == IdpItemStatus.Done),
                    Progress = live.Count == 0 ? 0 : (int)Math.Round(live.Average(i => (double)i.Progress)),
                    Items = r.Items.OrderBy(i => i.SortOrder).Select(i => new IdpItemDto
                    {
                        Id = i.Id, CompetencyId = i.CompetencyId, CompetencyName = i.CompetencyId.HasValue ? comps.GetValueOrDefault(i.CompetencyId.Value) : null,
                        CurrentLevel = i.CurrentLevel, TargetLevel = i.TargetLevel, ActivityType = i.ActivityType, Title = i.Title, Description = i.Description,
                        CourseId = i.CourseId, CourseTitle = i.CourseId.HasValue ? courses.GetValueOrDefault(i.CourseId.Value) : null,
                        MentorId = i.MentorId, MentorName = PerformanceCore.Name(people, i.MentorId), DueDate = i.DueDate, Status = i.Status,
                        Progress = i.Progress, Note = i.Note, CompletedAt = i.CompletedAt,
                    }).ToList(),
                    IsMine = mine,
                    CanEdit = r.Status is not (IdpStatus.Completed or IdpStatus.Cancelled) && (manage || (mine && r.Status is IdpStatus.Draft or IdpStatus.Returned)),
                    CanSubmit = mine && r.Status is IdpStatus.Draft or IdpStatus.Returned,
                    CanApprove = manage && (r.Status == IdpStatus.Submitted || (r.Status == IdpStatus.Draft && r.CreatedBy == caller.UserId)),
                    CanUpdateItems = (mine || manage) && r.Status == IdpStatus.Approved,
                });
            }
            return list;
        }
    }
}
