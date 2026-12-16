using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Learning;
using LoqaHR.Access.Models.Performance;
using LoqaHR.Dtos.Learning;
using LoqaHR.Dtos.Performance;
using LoqaHR.Dtos.Workflow;
using LoqaHR.Services.Performance;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Learning
{
    /// <summary>
    /// Course catalog, sessions and enrollments. An employee requests a seat (approval workflow
    /// "TrainingEnrollments", by default his direct manager); the manager or HR can enroll people directly.
    /// HR records attendance and results; a completion writes the learning record and completes the IDP
    /// activities linked to the course.
    /// </summary>
    public interface ILearningService
    {
        Task<ResponseDTO> Categories();
        Task<ResponseDTO> Courses(PerfCaller caller, bool manage, string? search, int? categoryId);
        Task<ResponseDTO> Course(int id, PerfCaller caller);
        Task<ResponseDTO> SaveCourse(SaveCourseDto dto, int userId);
        Task<ResponseDTO> DeleteCourse(int id);

        Task<ResponseDTO> Sessions(PerfCaller caller, int? courseId, bool upcomingOnly);
        Task<ResponseDTO> SaveSession(LearningSaveSessionDto dto, int userId);
        Task<ResponseDTO> CancelSession(int id, int userId);
        Task<ResponseDTO> Roster(int sessionId);
        Task<ResponseDTO> SaveAttendance(SaveAttendanceDto dto, int userId);

        Task<ResponseDTO> Request(EnrollRequestDto dto, PerfCaller caller);
        Task<ResponseDTO> Enroll(EnrollPeopleDto dto, PerfCaller caller);
        Task<ResponseDTO> CancelEnrollment(int id, PerfCaller caller);
        Task<ResponseDTO> CompleteSelfPaced(CompleteSelfPacedDto dto, PerfCaller caller);
        Task<ResponseDTO> Feedback(FeedbackDto dto, PerfCaller caller);
        Task<ResponseDTO> Enrollments(PerfCaller caller, bool team, EnrollmentStatus? status, string? search);
        Task<List<EnrollmentDto>> EnrollmentDtosAsync(List<EnrollmentModel> rows, PerfCaller caller);
    }

    public class LearningService : ILearningService
    {
        public const string Ok = "Done";
        private static readonly EnrollmentStatus[] Active = { EnrollmentStatus.PendingApproval, EnrollmentStatus.Enrolled };

        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;
        private readonly IWorkflowEngineService _workflow;

        public LearningService(AppDbContext db, PerformanceCore core, IWorkflowEngineService workflow)
        {
            _db = db;
            _core = core;
            _workflow = workflow;
        }

        // ================================================================== catalog

        public async Task<ResponseDTO> Categories()
        {
            var list = await _db.TrainingType!.AsNoTracking().OrderBy(t => t.Name).Select(t => new LookupDto { Id = t.Id, Name = t.Name }).ToListAsync();
            return ResponseDTO.Succeeded(Ok, list);
        }

        public async Task<ResponseDTO> Courses(PerfCaller caller, bool manage, string? search, int? categoryId)
        {
            var q = _db.Courses.AsNoTracking().Include(c => c.Category).Include(c => c.Competencies).AsQueryable();
            if (!(manage && caller.IsHr)) q = q.Where(c => c.IsActive);
            if (categoryId.HasValue) q = q.Where(c => c.CategoryId == categoryId);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                q = q.Where(c => c.Title.Contains(s) || c.Code.Contains(s) || (c.Description != null && c.Description.Contains(s)));
            }
            var courses = await q.OrderBy(c => c.Title).Take(1000).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await CourseDtosAsync(courses, caller));
        }

        public async Task<ResponseDTO> Course(int id, PerfCaller caller)
        {
            var c = await _db.Courses.AsNoTracking().Include(x => x.Category).Include(x => x.Competencies).FirstOrDefaultAsync(x => x.Id == id);
            if (c == null || (!c.IsActive && !caller.IsHr)) return ResponseDTO.Error("Course not found");
            return ResponseDTO.Succeeded(Ok, (await CourseDtosAsync(new() { c }, caller))[0]);
        }

        private async Task<List<CourseDto>> CourseDtosAsync(List<CourseModel> courses, PerfCaller caller)
        {
            var ids = courses.Select(c => c.Id).ToList();
            var today = DateTime.UtcNow.Date;
            var upcoming = await _db.CourseSessions.AsNoTracking().Where(s => ids.Contains(s.CourseId) && s.Status == SessionStatus.Open && s.StartDate >= today)
                .GroupBy(s => s.CourseId).Select(g => new { g.Key, N = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.N);
            var stats = await _db.Enrollments.AsNoTracking().Where(e => ids.Contains(e.CourseId) && e.Status == EnrollmentStatus.Completed)
                .GroupBy(e => e.CourseId)
                .Select(g => new { g.Key, N = g.Count(), R = g.Where(e => e.FeedbackRating != null).Average(e => (decimal?)e.FeedbackRating) })
                .ToDictionaryAsync(x => x.Key);
            var mine = await _db.Enrollments.AsNoTracking().Where(e => e.UserId == caller.UserId && ids.Contains(e.CourseId))
                .OrderByDescending(e => e.Id).Select(e => new { e.CourseId, e.Status }).ToListAsync();
            var compIds = courses.SelectMany(c => c.Competencies).Select(x => x.CompetencyId).Distinct().ToList();
            var comps = await _db.EvalCompetencies.AsNoTracking().Where(c => compIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name);
            var mandatory = (await LearningPlanService.MandatoryForAsync(_db, caller.UserId)).Select(m => m.CourseId).ToHashSet();
            return courses.Select(c => new CourseDto
            {
                Id = c.Id, Code = c.Code, Title = c.Title, Description = c.Description, CategoryId = c.CategoryId, CategoryName = c.Category?.Name,
                Delivery = c.Delivery, Provider = c.Provider, ProviderName = c.ProviderName, DurationHours = c.DurationHours, Cost = c.Cost,
                Url = c.Url, ExternalCode = c.ExternalCode, ValidityMonths = c.ValidityMonths, SelfEnroll = c.SelfEnroll, IsActive = c.IsActive,
                Competencies = c.Competencies.Select(x => new CourseCompetencyDto { CompetencyId = x.CompetencyId, CompetencyName = comps.GetValueOrDefault(x.CompetencyId), Level = x.Level }).ToList(),
                UpcomingSessions = upcoming.GetValueOrDefault(c.Id),
                Completions = stats.TryGetValue(c.Id, out var st) ? st.N : 0,
                AverageRating = stats.TryGetValue(c.Id, out var st2) && st2.R.HasValue ? decimal.Round(st2.R.Value, 1) : null,
                MyStatus = mine.FirstOrDefault(m => m.CourseId == c.Id)?.Status,
                IsMandatoryForMe = mandatory.Contains(c.Id),
            }).ToList();
        }

        public async Task<ResponseDTO> SaveCourse(SaveCourseDto dto, int userId)
        {
            var errors = new List<string>();
            var code = PerformanceCore.Clean(dto.Code, 30)?.ToUpperInvariant();
            var title = PerformanceCore.Clean(dto.Title, 200);
            if (code == null) errors.Add("Code is required");
            if (title == null) errors.Add("Title is required");
            if (dto.DurationHours < 0 || dto.DurationHours > 2000) errors.Add("Duration is 0 to 2000 hours");
            if (dto.Cost < 0 || dto.Cost > 10_000_000) errors.Add("The cost is 0 to 10,000,000");
            if (dto.ValidityMonths is < 1 or > 120) errors.Add("Validity is 1 to 120 months");
            if (dto.CategoryId.HasValue && !await _db.TrainingType!.AnyAsync(t => t.Id == dto.CategoryId)) errors.Add("Category not found");
            if (code != null && await _db.Courses.AnyAsync(c => c.Code == code && c.Id != dto.Id)) errors.Add($"The code {code} is used by another course");
            var ext = PerformanceCore.Clean(dto.ExternalCode, 100);
            if (ext != null && await _db.Courses.AnyAsync(c => c.ExternalCode == ext && c.Id != dto.Id)) errors.Add($"The platform code {ext} is used by another course");
            var comps = (dto.Competencies ?? new()).Where(c => c.CompetencyId > 0).ToList();
            if (comps.GroupBy(c => c.CompetencyId).Any(g => g.Count() > 1)) errors.Add("Each competency can be used once");
            if (comps.Any(c => c.Level is < 1 or > 5)) errors.Add("Levels are 1 to 5");
            var compIds = comps.Select(c => c.CompetencyId).ToList();
            if (await _db.EvalCompetencies.CountAsync(c => compIds.Contains(c.Id)) != compIds.Count) errors.Add("Competency not found");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            CourseModel c;
            if (dto.Id > 0)
            {
                var found = await _db.Courses.Include(x => x.Competencies).FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Course not found");
                c = found;
            }
            else
            {
                c = new CourseModel { CreatedBy = userId };
                _db.Courses.Add(c);
            }
            c.Code = code!;
            c.Title = title!;
            c.Description = PerformanceCore.Clean(dto.Description, 3000);
            c.CategoryId = dto.CategoryId;
            c.Delivery = dto.Delivery;
            c.Provider = dto.Provider;
            c.ProviderName = PerformanceCore.Clean(dto.ProviderName, 150);
            c.DurationHours = decimal.Round(dto.DurationHours, 1);
            c.Cost = decimal.Round(dto.Cost, 2);
            c.Url = PerformanceCore.Clean(dto.Url, 500);
            c.ExternalCode = ext;
            c.ValidityMonths = dto.ValidityMonths;
            c.SelfEnroll = dto.SelfEnroll;
            c.IsActive = dto.IsActive;
            c.UpdatedBy = userId;
            _db.CourseCompetencies.RemoveRange(c.Competencies.Where(x => !compIds.Contains(x.CompetencyId)));
            foreach (var i in comps)
            {
                var row = c.Competencies.FirstOrDefault(x => x.CompetencyId == i.CompetencyId);
                if (row == null) c.Competencies.Add(row = new CourseCompetencyModel { CompetencyId = i.CompetencyId, CreatedBy = userId });
                row.Level = i.Level;
            }
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", c.Id);
        }

        public async Task<ResponseDTO> DeleteCourse(int id)
        {
            var c = await _db.Courses.FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) return ResponseDTO.Error("Course not found");
            if (await _db.CourseSessions.AnyAsync(s => s.CourseId == id) || await _db.Enrollments.AnyAsync(e => e.CourseId == id)
                || await _db.LearningPlanCourses.AnyAsync(p => p.CourseId == id) || await _db.IdpItems.AnyAsync(i => i.CourseId == id))
                return ResponseDTO.Error("The course has sessions, enrollments or plans: deactivate it instead");
            _db.Courses.Remove(c);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================== sessions

        public async Task<ResponseDTO> Sessions(PerfCaller caller, int? courseId, bool upcomingOnly)
        {
            var today = DateTime.UtcNow.Date;
            var q = _db.CourseSessions.AsNoTracking().Include(s => s.Course).AsQueryable();
            if (courseId.HasValue) q = q.Where(s => s.CourseId == courseId);
            if (upcomingOnly) q = q.Where(s => s.EndDate >= today && s.Status != SessionStatus.Cancelled);
            if (!caller.IsHr) q = q.Where(s => s.Status != SessionStatus.Planned && s.Course!.IsActive);
            var rows = await q.OrderBy(s => s.StartDate).Take(500).ToListAsync();
            var ids = rows.Select(s => s.Id).ToList();
            var counts = await _db.Enrollments.AsNoTracking().Where(e => e.SessionId != null && ids.Contains(e.SessionId.Value))
                .GroupBy(e => e.SessionId!.Value)
                .Select(g => new
                {
                    g.Key,
                    Enrolled = g.Count(e => e.Status == EnrollmentStatus.Enrolled || e.Status == EnrollmentStatus.Completed || e.Status == EnrollmentStatus.NoShow || e.Status == EnrollmentStatus.Failed),
                    Pending = g.Count(e => e.Status == EnrollmentStatus.PendingApproval),
                })
                .ToDictionaryAsync(x => x.Key);
            var mine = await _db.Enrollments.AsNoTracking().Where(e => e.UserId == caller.UserId && e.SessionId != null && ids.Contains(e.SessionId.Value))
                .OrderByDescending(e => e.Id).Select(e => new { e.Id, e.SessionId, e.Status }).ToListAsync();
            return ResponseDTO.Succeeded(Ok, rows.Select(s =>
            {
                counts.TryGetValue(s.Id, out var n);
                var enrolled = n?.Enrolled ?? 0;
                var my = mine.FirstOrDefault(m => m.SessionId == s.Id && m.Status != EnrollmentStatus.Cancelled && m.Status != EnrollmentStatus.Rejected);
                return new SessionDto
                {
                    Id = s.Id, CourseId = s.CourseId, CourseTitle = s.Course!.Title, CourseCode = s.Course.Code, Delivery = s.Course.Delivery,
                    StartDate = s.StartDate, EndDate = s.EndDate, EnrollmentDeadline = s.EnrollmentDeadline, Location = s.Location, OnlineLink = s.OnlineLink,
                    Instructor = s.Instructor, Capacity = s.Capacity, Status = s.Status, Notes = s.Notes, Enrolled = enrolled, Pending = n?.Pending ?? 0,
                    SeatsLeft = s.Capacity == 0 ? 999 : Math.Max(0, s.Capacity - enrolled),
                    CanRequest = Requestable(s, enrolled, today) && s.Course.SelfEnroll && my == null,
                    MyStatus = my?.Status,
                    MyEnrollmentId = my?.Id,
                };
            }).ToList());
        }

        private static bool Requestable(CourseSessionModel s, int enrolled, DateTime today) =>
            s.Status == SessionStatus.Open && s.StartDate.Date >= today && (s.EnrollmentDeadline == null || s.EnrollmentDeadline >= today)
            && (s.Capacity == 0 || enrolled < s.Capacity);

        public async Task<ResponseDTO> SaveSession(LearningSaveSessionDto dto, int userId)
        {
            var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == dto.CourseId);
            if (course == null) return ResponseDTO.Error("Course not found");
            var errors = new List<string>();
            var start = PerformanceCore.Date(dto.StartDate);
            var end = PerformanceCore.Date(dto.EndDate);
            var deadline = PerformanceCore.Date(dto.EnrollmentDeadline);
            if (start == null || end == null) errors.Add("Start and end dates are required");
            else if (end < start) errors.Add("The end date must be on or after the start date");
            if (deadline.HasValue && start.HasValue && deadline > start) errors.Add("The enrollment deadline must be before the start");
            if (dto.Capacity is < 0 or > 10000) errors.Add("Capacity is 0 (no limit) to 10000");
            if (dto.Status is SessionStatus.Completed or SessionStatus.Cancelled) errors.Add("Complete a session from attendance, cancel it with cancel");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            CourseSessionModel s;
            if (dto.Id > 0)
            {
                var found = await _db.CourseSessions.FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Session not found");
                if (found.Status is SessionStatus.Completed or SessionStatus.Cancelled) return ResponseDTO.Error("The session is closed");
                if (found.CourseId != dto.CourseId) return ResponseDTO.Error("The course of a session can't change");
                var enrolled = await _db.Enrollments.CountAsync(e => e.SessionId == found.Id && e.Status == EnrollmentStatus.Enrolled);
                if (dto.Capacity > 0 && dto.Capacity < enrolled) return ResponseDTO.Error($"{enrolled} employees are enrolled: the capacity can't be lower");
                s = found;
            }
            else
            {
                s = new CourseSessionModel { CourseId = course.Id, CreatedBy = userId };
                _db.CourseSessions.Add(s);
            }
            var datesChanged = s.Id > 0 && (s.StartDate != start || s.EndDate != end);
            s.StartDate = start!.Value;
            s.EndDate = end!.Value;
            s.EnrollmentDeadline = deadline;
            s.Location = PerformanceCore.Clean(dto.Location, 200);
            s.OnlineLink = PerformanceCore.Clean(dto.OnlineLink, 500);
            s.Instructor = PerformanceCore.Clean(dto.Instructor, 150);
            s.Capacity = dto.Capacity;
            s.Status = dto.Status;
            s.Notes = PerformanceCore.Clean(dto.Notes, 1000);
            s.UpdatedBy = userId;
            await _db.SaveChangesAsync();
            if (datesChanged)
                foreach (var u in await _db.Enrollments.Where(e => e.SessionId == s.Id && e.Status == EnrollmentStatus.Enrolled).Select(e => e.UserId).ToListAsync())
                    await _core.NotifyAsync(u, $"تغير موعد دورة {course.Title}: {s.StartDate:yyyy-MM-dd}", $"The date of {course.Title} changed: {s.StartDate:yyyy-MM-dd}");
            return ResponseDTO.Succeeded("Saved", s.Id);
        }

        public async Task<ResponseDTO> CancelSession(int id, int userId)
        {
            var s = await _db.CourseSessions.Include(x => x.Course).FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return ResponseDTO.Error("Session not found");
            if (s.Status is SessionStatus.Completed or SessionStatus.Cancelled) return ResponseDTO.Error("The session is closed");
            var rows = await _db.Enrollments.Where(e => e.SessionId == id && Active.Contains(e.Status)).ToListAsync();
            foreach (var e in rows)
            {
                if (e.Status == EnrollmentStatus.PendingApproval)
                    await _workflow.CancelWorkflowAsync(WorkFlowTypeName.TrainingEnrollments, e.Id, userId, "Session cancelled");
                e.Status = EnrollmentStatus.Cancelled;
                e.UpdatedBy = userId;
            }
            s.Status = SessionStatus.Cancelled;
            s.UpdatedBy = userId;
            await _db.SaveChangesAsync();
            foreach (var u in rows.Select(r => r.UserId).Distinct())
                await _core.NotifyAsync(u, $"أُلغيت جلسة دورة {s.Course!.Title} ({s.StartDate:yyyy-MM-dd})", $"The {s.Course.Title} session of {s.StartDate:yyyy-MM-dd} was cancelled");
            return ResponseDTO.Succeeded("Cancelled");
        }

        public async Task<ResponseDTO> Roster(int sessionId)
        {
            var s = await _db.CourseSessions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == sessionId);
            if (s == null) return ResponseDTO.Error("Session not found");
            var rows = await _db.Enrollments.AsNoTracking().Include(e => e.Course).Include(e => e.Session)
                .Where(e => e.SessionId == sessionId && e.Status != EnrollmentStatus.Cancelled && e.Status != EnrollmentStatus.Rejected)
                .ToListAsync();
            var dtos = await EnrollmentDtosAsync(rows, new PerfCaller(0, true));
            return ResponseDTO.Succeeded(Ok, dtos.OrderBy(d => d.Status == EnrollmentStatus.PendingApproval ? 1 : 0).ThenBy(d => d.Employee.Name).ToList());
        }

        public async Task<ResponseDTO> SaveAttendance(SaveAttendanceDto dto, int userId)
        {
            var s = await _db.CourseSessions.Include(x => x.Course).FirstOrDefaultAsync(x => x.Id == dto.SessionId);
            if (s == null) return ResponseDTO.Error("Session not found");
            if (s.Status == SessionStatus.Cancelled) return ResponseDTO.Error("The session is cancelled");
            if (s.StartDate.Date > DateTime.UtcNow.Date) return ResponseDTO.Error("Attendance is recorded once the session started");
            var ids = (dto.Rows ?? new()).Select(r => r.EnrollmentId).ToList();
            var rows = await _db.Enrollments.Where(e => e.SessionId == s.Id && ids.Contains(e.Id)).ToListAsync();
            var errors = new List<string>();
            foreach (var r in dto.Rows ?? new())
            {
                var e = rows.FirstOrDefault(x => x.Id == r.EnrollmentId);
                if (e == null) { errors.Add($"Enrollment {r.EnrollmentId} is not in this session"); continue; }
                if (e.Status is EnrollmentStatus.PendingApproval or EnrollmentStatus.Cancelled or EnrollmentStatus.Rejected) continue;
                if (r.Status is not (EnrollmentStatus.Enrolled or EnrollmentStatus.Completed or EnrollmentStatus.NoShow or EnrollmentStatus.Failed))
                { errors.Add("The result is completed, no-show or failed"); continue; }
                if (r.Score is < 0 or > 100) { errors.Add("The score is 0 to 100"); continue; }
                if (r.Hours is < 0 or > 2000) { errors.Add("Hours are 0 to 2000"); continue; }
                var on = PerformanceCore.Date(r.CompletedOn) ?? s.EndDate.Date;
                if (r.Status == EnrollmentStatus.Completed)
                {
                    if (e.Status != EnrollmentStatus.Completed)
                        await LearningCompletion.CompleteAsync(_db, e, s.Course!, on, r.Score, r.Hours, r.CertificateNumber, userId);
                    else
                        await LearningCompletion.UpdateResultAsync(_db, e, s.Course!, on, r.Score, r.Hours, r.CertificateNumber, userId);
                }
                else
                {
                    if (e.Status == EnrollmentStatus.Completed) await LearningCompletion.UndoAsync(_db, e);
                    e.Status = r.Status;
                    e.Score = r.Status == EnrollmentStatus.Failed ? r.Score : null;
                    e.CompletedOn = null;
                }
                e.UpdatedBy = userId;
            }
            if (errors.Count > 0) return PerformanceCore.Fail(errors);
            if (dto.CloseSession)
            {
                var open = await _db.Enrollments.CountAsync(e => e.SessionId == s.Id && e.Status == EnrollmentStatus.Enrolled && !ids.Contains(e.Id));
                var stillEnrolled = (dto.Rows ?? new()).Count(r => r.Status == EnrollmentStatus.Enrolled);
                if (open + stillEnrolled > 0) return ResponseDTO.Error("Mark every participant before closing the session");
                s.Status = SessionStatus.Completed;
                foreach (var p in await _db.Enrollments.Where(e => e.SessionId == s.Id && e.Status == EnrollmentStatus.PendingApproval).ToListAsync())
                {
                    await _workflow.CancelWorkflowAsync(WorkFlowTypeName.TrainingEnrollments, p.Id, userId, "Session completed");
                    p.Status = EnrollmentStatus.Cancelled;
                }
            }
            s.UpdatedBy = userId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }

        // ================================================================== enrollments

        /// <summary>Self-request: a seat in a session (or a self-paced e-learning course) through the approval workflow.</summary>
        public async Task<ResponseDTO> Request(EnrollRequestDto dto, PerfCaller caller)
        {
            var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == dto.CourseId && c.IsActive);
            if (course == null) return ResponseDTO.Error("Course not found");
            if (!course.SelfEnroll) return ResponseDTO.Error("This course is assigned by HR or your manager");
            var check = await CanEnrollAsync(course, dto.SessionId, caller.UserId);
            if (check != null) return ResponseDTO.Error(check);
            if (dto.IdpItemId.HasValue && !await _db.IdpItems.AnyAsync(i => i.Id == dto.IdpItemId && i.Idp!.UserId == caller.UserId))
                return ResponseDTO.Error("Development activity not found");

            var e = new EnrollmentModel
            {
                CourseId = course.Id, SessionId = dto.SessionId, UserId = caller.UserId, Source = dto.IdpItemId.HasValue ? EnrollmentSource.Idp : EnrollmentSource.Self,
                IdpItemId = dto.IdpItemId, Status = EnrollmentStatus.PendingApproval, Reason = PerformanceCore.Clean(dto.Reason, 1000),
                RequestedBy = caller.UserId, CreatedBy = caller.UserId,
            };
            _db.Enrollments.Add(e);
            await _db.SaveChangesAsync();
            var started = await _workflow.StartWorkflowAsync(WorkFlowTypeName.TrainingEnrollments, e.Id, caller.UserId, null);
            if (!started.IsSuccess)
            {
                _db.Enrollments.Remove(e);
                await _db.SaveChangesAsync();
                return ResponseDTO.Error(string.IsNullOrEmpty(started.Message) ? "The approval could not start" : started.Message);
            }
            return ResponseDTO.Succeeded("Sent for approval", e.Id);
        }

        /// <summary>null = can enroll; otherwise why not.</summary>
        private async Task<string?> CanEnrollAsync(CourseModel course, int? sessionId, int userId)
        {
            if (sessionId.HasValue)
            {
                var s = await _db.CourseSessions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == sessionId && x.CourseId == course.Id);
                if (s == null) return "Session not found";
                var enrolled = await _db.Enrollments.CountAsync(e => e.SessionId == s.Id && e.Status == EnrollmentStatus.Enrolled);
                if (!Requestable(s, enrolled, DateTime.UtcNow.Date))
                    return s.Capacity > 0 && enrolled >= s.Capacity ? "The session is full" : "The session is not open for enrollment";
            }
            else if (course.Delivery != CourseDelivery.ELearning)
                return "Choose a session";
            if (await _db.Enrollments.AnyAsync(e => e.UserId == userId && e.CourseId == course.Id && Active.Contains(e.Status)))
                return "Already enrolled or waiting for approval in this course";
            return null;
        }

        public async Task<ResponseDTO> Enroll(EnrollPeopleDto dto, PerfCaller caller)
        {
            var course = await _db.Courses.FirstOrDefaultAsync(c => c.Id == dto.CourseId && c.IsActive);
            if (course == null) return ResponseDTO.Error("Course not found");
            var userIds = (dto.UserIds ?? new()).Distinct().ToList();
            if (userIds.Count == 0) return ResponseDTO.Error("Choose the employees");
            if (userIds.Count > 500) return ResponseDTO.Error("At most 500 employees at once");
            var errors = new List<string>();
            var people = await _core.PeopleAsync(userIds.Select(u => (int?)u));
            var added = new List<EnrollmentModel>();
            foreach (var u in userIds)
            {
                var name = PerformanceCore.Person(people, u).Name;
                if (!await _core.CanManageAsync(caller, u)) { errors.Add($"{name}: not in your team"); continue; }
                var why = await CanEnrollAsync(course, dto.SessionId, u);
                // the session may fill up with this batch
                if (why == null && dto.SessionId.HasValue)
                {
                    var s = await _db.CourseSessions.AsNoTracking().FirstAsync(x => x.Id == dto.SessionId);
                    var enrolled = await _db.Enrollments.CountAsync(e => e.SessionId == s.Id && e.Status == EnrollmentStatus.Enrolled) + added.Count;
                    if (s.Capacity > 0 && enrolled >= s.Capacity) why = "The session is full";
                }
                if (why != null) { errors.Add($"{name}: {why}"); continue; }
                added.Add(new EnrollmentModel
                {
                    CourseId = course.Id, SessionId = dto.SessionId, UserId = u,
                    Source = dto.LearningPlanId.HasValue ? EnrollmentSource.LearningPlan : caller.IsHr ? EnrollmentSource.Hr : EnrollmentSource.Manager,
                    LearningPlanId = dto.LearningPlanId, Status = EnrollmentStatus.Enrolled, Reason = PerformanceCore.Clean(dto.Reason, 1000),
                    RequestedBy = caller.UserId, ApprovedBy = caller.UserId, ApprovedOn = DateTime.UtcNow, CreatedBy = caller.UserId,
                });
            }
            if (added.Count == 0) return PerformanceCore.Fail(errors);
            _db.Enrollments.AddRange(added);
            await _db.SaveChangesAsync();
            var when = dto.SessionId.HasValue ? (await _db.CourseSessions.AsNoTracking().FirstAsync(x => x.Id == dto.SessionId)).StartDate.ToString("yyyy-MM-dd") : null;
            foreach (var e in added)
                await _core.NotifyAsync(e.UserId, $"تم تسجيلك في دورة {course.Title}" + (when != null ? $" ({when})" : ""), $"You are enrolled in {course.Title}" + (when != null ? $" ({when})" : ""));
            return errors.Count == 0
                ? ResponseDTO.Succeeded($"{added.Count} enrolled", added.Count)
                : ResponseDTO.ErrorData($"{added.Count} enrolled; not enrolled:", errors);
        }

        public async Task<ResponseDTO> CancelEnrollment(int id, PerfCaller caller)
        {
            var e = await _db.Enrollments.Include(x => x.Session).FirstOrDefaultAsync(x => x.Id == id);
            if (e == null) return ResponseDTO.Error("Enrollment not found");
            var own = e.UserId == caller.UserId;
            if (!own && !await _core.CanManageAsync(caller, e.UserId)) return ResponseDTO.Error("Enrollment not found");
            if (!Active.Contains(e.Status)) return ResponseDTO.Error("Only a pending or enrolled seat can be cancelled");
            if (e.Session != null && e.Session.StartDate.Date <= DateTime.UtcNow.Date && !caller.IsHr) return ResponseDTO.Error("The session already started: ask HR");
            if (e.Status == EnrollmentStatus.PendingApproval)
                await _workflow.CancelWorkflowAsync(WorkFlowTypeName.TrainingEnrollments, e.Id, caller.UserId, own ? "Cancelled by the employee" : "Cancelled");
            e.Status = EnrollmentStatus.Cancelled;
            e.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            if (!own) await _core.NotifyAsync(e.UserId, "أُلغي تسجيلك في دورة تدريبية", "Your training enrollment was cancelled");
            return ResponseDTO.Succeeded("Cancelled");
        }

        /// <summary>Self-paced e-learning: the employee (or HR) records the completion.</summary>
        public async Task<ResponseDTO> CompleteSelfPaced(CompleteSelfPacedDto dto, PerfCaller caller)
        {
            var e = await _db.Enrollments.Include(x => x.Course).FirstOrDefaultAsync(x => x.Id == dto.EnrollmentId);
            if (e == null || (e.UserId != caller.UserId && !caller.IsHr)) return ResponseDTO.Error("Enrollment not found");
            if (e.SessionId != null) return ResponseDTO.Error("Session results are recorded by HR");
            if (e.Status != EnrollmentStatus.Enrolled) return ResponseDTO.Error("Only an enrolled course can be completed");
            if (dto.Score is < 0 or > 100) return ResponseDTO.Error("The score is 0 to 100");
            var on = PerformanceCore.Date(dto.CompletedOn) ?? DateTime.UtcNow.Date;
            if (on > DateTime.UtcNow.Date.AddDays(1)) return ResponseDTO.Error("The completion date can't be in the future");
            await LearningCompletion.CompleteAsync(_db, e, e.Course!, on, dto.Score, dto.Hours, dto.CertificateNumber, caller.UserId);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> Feedback(FeedbackDto dto, PerfCaller caller)
        {
            var e = await _db.Enrollments.FirstOrDefaultAsync(x => x.Id == dto.EnrollmentId);
            if (e == null || e.UserId != caller.UserId) return ResponseDTO.Error("Enrollment not found");
            if (e.Status != EnrollmentStatus.Completed) return ResponseDTO.Error("Evaluate a course after completing it");
            if (dto.Rating is < 1 or > 5) return ResponseDTO.Error("The rating is 1 to 5");
            e.FeedbackRating = dto.Rating;
            e.FeedbackComment = PerformanceCore.Clean(dto.Comment, 2000);
            e.FeedbackAt = DateTime.UtcNow;
            e.UpdatedBy = caller.UserId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Thank you");
        }

        public async Task<ResponseDTO> Enrollments(PerfCaller caller, bool team, EnrollmentStatus? status, string? search)
        {
            var q = _db.Enrollments.AsNoTracking().Include(e => e.Course).Include(e => e.Session).AsQueryable();
            if (!team) q = q.Where(e => e.UserId == caller.UserId);
            else if (!caller.IsHr)
            {
                var ids = _core.TeamIds(caller.UserId);
                q = q.Where(e => ids.Contains(e.UserId));
            }
            if (status.HasValue) q = q.Where(e => e.Status == status);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                var users = _db.Users.Where(u => (u.FirstName + " " + u.LastName).Contains(s) || u.UniqueId!.Contains(s)).Select(u => u.Id);
                q = q.Where(e => users.Contains(e.UserId) || e.Course!.Title.Contains(s));
            }
            var rows = await q.OrderByDescending(e => e.Id).Take(1000).ToListAsync();
            return ResponseDTO.Succeeded(Ok, await EnrollmentDtosAsync(rows, caller));
        }

        public async Task<List<EnrollmentDto>> EnrollmentDtosAsync(List<EnrollmentModel> rows, PerfCaller caller)
        {
            var people = await _core.PeopleAsync(rows.Select(r => (int?)r.UserId));
            var today = DateTime.UtcNow.Date;
            return rows.Select(e => new EnrollmentDto
            {
                Id = e.Id,
                Employee = PerformanceCore.Person(people, e.UserId),
                CourseId = e.CourseId,
                CourseTitle = e.Course?.Title ?? "",
                CourseCode = e.Course?.Code,
                Delivery = e.Course?.Delivery ?? CourseDelivery.Classroom,
                Url = e.Course?.Url,
                SessionId = e.SessionId,
                SessionStart = e.Session?.StartDate,
                SessionEnd = e.Session?.EndDate,
                Location = e.Session?.Location,
                OnlineLink = e.Status == EnrollmentStatus.Enrolled ? e.Session?.OnlineLink : null,
                Source = e.Source,
                Status = e.Status,
                Reason = e.Reason,
                CreatedAt = e.CreatedAt,
                CompletedOn = e.CompletedOn,
                Score = e.Score,
                Hours = e.Hours,
                CertificateNumber = e.CertificateNumber,
                FeedbackRating = e.FeedbackRating,
                FeedbackComment = e.FeedbackComment,
                CanCancel = Active.Contains(e.Status) && (e.Session == null || e.Session.StartDate.Date > today || caller.IsHr),
                CanGiveFeedback = e.UserId == caller.UserId && e.Status == EnrollmentStatus.Completed && e.FeedbackRating == null,
            }).ToList();
        }
    }

    /// <summary>What a completion does: the enrollment, the learning record and the linked IDP activities.</summary>
    public static class LearningCompletion
    {
        public static async Task<LearningRecordModel> CompleteAsync(AppDbContext db, EnrollmentModel e, CourseModel course, DateTime on, decimal? score, decimal? hours,
            string? certificate, int byUserId)
        {
            e.Status = EnrollmentStatus.Completed;
            e.CompletedOn = on.Date;
            e.Score = score;
            e.Hours = hours ?? course.DurationHours;
            e.CertificateNumber = PerformanceCore.Clean(certificate, 100);
            e.UpdatedBy = byUserId;
            var record = new LearningRecordModel
            {
                UserId = e.UserId,
                Type = course.Delivery == CourseDelivery.ELearning ? LearningRecordType.ELearning : LearningRecordType.Course,
                Source = LearningRecordSource.Enrollment,
                Title = course.Title,
                CourseId = course.Id,
                EnrollmentId = e.Id,
                Provider = course.Provider == CourseProvider.External ? course.ProviderName : null,
                CompletedOn = on.Date,
                Hours = e.Hours ?? 0,
                Score = score,
                CertificateNumber = e.CertificateNumber,
                ExpiresOn = course.ValidityMonths.HasValue ? on.Date.AddMonths(course.ValidityMonths.Value) : null,
                TenantId = e.TenantId,
                CreatedBy = byUserId,
            };
            db.LearningRecords.Add(record);
            await CompleteIdpActivitiesAsync(db, e.UserId, course.Id, on);
            return record;
        }

        public static async Task UpdateResultAsync(AppDbContext db, EnrollmentModel e, CourseModel course, DateTime on, decimal? score, decimal? hours,
            string? certificate, int byUserId)
        {
            e.CompletedOn = on.Date;
            e.Score = score;
            e.Hours = hours ?? course.DurationHours;
            e.CertificateNumber = PerformanceCore.Clean(certificate, 100);
            var r = await db.LearningRecords.FirstOrDefaultAsync(x => x.EnrollmentId == e.Id);
            if (r == null) return;
            r.CompletedOn = on.Date;
            r.Score = score;
            r.Hours = e.Hours ?? 0;
            r.CertificateNumber = e.CertificateNumber;
            r.ExpiresOn = course.ValidityMonths.HasValue ? on.Date.AddMonths(course.ValidityMonths.Value) : null;
            r.UpdatedBy = byUserId;
        }

        /// <summary>A completion marked by mistake: remove its learning record (IDP activities stay as they are).</summary>
        public static async Task UndoAsync(AppDbContext db, EnrollmentModel e)
        {
            var r = await db.LearningRecords.FirstOrDefaultAsync(x => x.EnrollmentId == e.Id);
            if (r != null) db.LearningRecords.Remove(r);
        }

        /// <summary>Approved IDP activities on this course become done; a plan with every activity done is completed.</summary>
        public static async Task CompleteIdpActivitiesAsync(AppDbContext db, int userId, int courseId, DateTime on)
        {
            var items = await db.IdpItems.Include(i => i.Idp).ThenInclude(p => p!.Items)
                .Where(i => i.CourseId == courseId && i.Idp!.UserId == userId && i.Idp.Status == IdpStatus.Approved
                            && i.Status != IdpItemStatus.Done && i.Status != IdpItemStatus.Cancelled)
                .ToListAsync();
            foreach (var i in items)
            {
                i.Status = IdpItemStatus.Done;
                i.Progress = 100;
                i.CompletedAt = on;
                var plan = i.Idp!;
                if (plan.Items.All(x => x.Status is IdpItemStatus.Done or IdpItemStatus.Cancelled))
                {
                    plan.Status = IdpStatus.Completed;
                    plan.CompletedAt = DateTime.UtcNow;
                }
            }
        }
    }
}
