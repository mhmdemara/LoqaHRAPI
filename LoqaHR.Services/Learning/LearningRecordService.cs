using System.Globalization;
using ClosedXML.Excel;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Learning;
using LoqaHR.Access.Models.Performance;
using LoqaHR.Dtos.Learning;
using LoqaHR.Dtos.Performance;
using LoqaHR.Services.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Learning
{
    /// <summary>
    /// The unified learning record (completions, approved external training, e-learning imports, manual lines),
    /// e-learning completions import (Excel file or JSON from an integration), professional licenses
    /// (employee documents of a license type), "my learning", the HR summary and the training needs from IDPs.
    /// </summary>
    public interface ILearningRecordService
    {
        Task<ResponseDTO> Records(PerfCaller caller, int? userId, string? search, int? year);
        Task<ResponseDTO> SaveRecord(SaveLearningRecordDto dto, int byUserId);
        Task<ResponseDTO> DeleteRecord(int id);
        Task<byte[]> ImportTemplateAsync();
        Task<ResponseDTO> ImportFile(Stream file, bool apply, int byUserId);
        Task<ResponseDTO> ImportRows(List<CompletionImportRowDto> rows, bool apply, int byUserId);
        Task<ResponseDTO> Licenses(PerfCaller caller, bool team, LicenseState? state, string? search);
        Task<ResponseDTO> MyLearning(PerfCaller caller);
        Task<ResponseDTO> Summary(PerfCaller caller);
        Task<ResponseDTO> TrainingNeeds(PerfCaller caller);
    }

    public class LearningRecordService : ILearningRecordService
    {
        private readonly AppDbContext _db;
        private readonly PerformanceCore _core;
        private readonly ILearningService _learning;

        public LearningRecordService(AppDbContext db, PerformanceCore core, ILearningService learning)
        {
            _db = db;
            _core = core;
            _learning = learning;
        }

        // ================================================================== record

        public async Task<ResponseDTO> Records(PerfCaller caller, int? userId, string? search, int? year)
        {
            var q = _db.LearningRecords.AsNoTracking().Include(r => r.Course).AsQueryable();
            if (userId.HasValue)
            {
                if (!await _core.CanSeeAsync(caller, userId.Value)) return ResponseDTO.Error("Employee not found");
                q = q.Where(r => r.UserId == userId);
            }
            else if (!caller.IsHr)
            {
                var team = _core.TeamIds(caller.UserId);
                q = q.Where(r => team.Contains(r.UserId));
            }
            if (year.HasValue) q = q.Where(r => r.CompletedOn.Year == year);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                var users = _db.Users.Where(u => (u.FirstName + " " + u.LastName).Contains(s) || u.UniqueId!.Contains(s)).Select(u => u.Id);
                q = q.Where(r => users.Contains(r.UserId) || r.Title.Contains(s));
            }
            var rows = await q.OrderByDescending(r => r.CompletedOn).ThenByDescending(r => r.Id).Take(3000).ToListAsync();
            return ResponseDTO.Succeeded(LearningService.Ok, await RecordDtosAsync(rows));
        }

        private async Task<List<LearningRecordDto>> RecordDtosAsync(List<LearningRecordModel> rows)
        {
            var people = await _core.PeopleAsync(rows.Select(r => (int?)r.UserId));
            var today = DateTime.UtcNow.Date;
            return rows.Select(r => new LearningRecordDto
            {
                Id = r.Id, Employee = PerformanceCore.Person(people, r.UserId), Type = r.Type, Source = r.Source, Title = r.Title,
                CourseId = r.CourseId, CourseCode = r.Course?.Code, Provider = r.Provider, CompletedOn = r.CompletedOn, Hours = r.Hours,
                Score = r.Score, CertificateNumber = r.CertificateNumber, ExpiresOn = r.ExpiresOn, IsExpired = r.ExpiresOn < today, Notes = r.Notes,
            }).ToList();
        }

        public async Task<ResponseDTO> SaveRecord(SaveLearningRecordDto dto, int byUserId)
        {
            var errors = new List<string>();
            var title = PerformanceCore.Clean(dto.Title, 250);
            var on = PerformanceCore.Date(dto.CompletedOn);
            var expires = PerformanceCore.Date(dto.ExpiresOn);
            CourseModel? course = null;
            if (dto.CourseId.HasValue)
            {
                course = await _db.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.CourseId);
                if (course == null) errors.Add("Course not found");
                title ??= course?.Title;
            }
            if (!await _db.Users.AnyAsync(u => u.Id == dto.UserId)) errors.Add("Employee not found");
            if (title == null) errors.Add("Title is required");
            if (on == null) errors.Add("Completion date is required");
            else if (on > DateTime.UtcNow.Date.AddDays(1)) errors.Add("The completion date can't be in the future");
            if (expires.HasValue && on.HasValue && expires <= on) errors.Add("The expiry must be after the completion");
            if (dto.Hours is < 0 or > 2000) errors.Add("Hours are 0 to 2000");
            if (dto.Score is < 0 or > 100) errors.Add("The score is 0 to 100");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            LearningRecordModel r;
            if (dto.Id > 0)
            {
                var found = await _db.LearningRecords.FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Record not found");
                if (found.Source != LearningRecordSource.Manual) return ResponseDTO.Error("Only lines entered by hand can be edited here");
                r = found;
            }
            else
            {
                r = new LearningRecordModel { Source = LearningRecordSource.Manual, CreatedBy = byUserId };
                _db.LearningRecords.Add(r);
            }
            r.UserId = dto.UserId;
            r.Type = dto.Type;
            r.Title = title!;
            r.CourseId = dto.CourseId;
            r.Provider = PerformanceCore.Clean(dto.Provider, 150);
            r.CompletedOn = on!.Value;
            r.Hours = decimal.Round(dto.Hours, 1);
            r.Score = dto.Score;
            r.CertificateNumber = PerformanceCore.Clean(dto.CertificateNumber, 100);
            r.ExpiresOn = expires ?? (course?.ValidityMonths is int m ? on.Value.AddMonths(m) : null);
            r.Notes = PerformanceCore.Clean(dto.Notes, 1000);
            r.UpdatedBy = byUserId;
            await _db.SaveChangesAsync();
            if (dto.Id == 0 && course != null) { await LearningCompletion.CompleteIdpActivitiesAsync(_db, r.UserId, course.Id, on.Value); await _db.SaveChangesAsync(); }
            return ResponseDTO.Succeeded("Saved", r.Id);
        }

        public async Task<ResponseDTO> DeleteRecord(int id)
        {
            var r = await _db.LearningRecords.FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return ResponseDTO.Error("Record not found");
            if (r.Source == LearningRecordSource.Enrollment) return ResponseDTO.Error("A course completion is changed from the session attendance");
            _db.LearningRecords.Remove(r);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================== e-learning completions import

        private static readonly (string Key, string Label)[] ImportColumns =
        {
            ("EmployeeCode", "رقم الموظف / Employee code *"),
            ("CourseCode", "كود الدورة أو كودها في المنصة / Course or platform code *"),
            ("CompletedOn", "تاريخ الإكمال / Completed on * (yyyy-mm-dd)"),
            ("Score", "الدرجة / Score (0-100)"),
            ("Hours", "الساعات / Hours"),
            ("CertificateNumber", "رقم الشهادة / Certificate number"),
        };

        public Task<byte[]> ImportTemplateAsync()
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Completions");
            ws.RightToLeft = true;
            for (var i = 0; i < ImportColumns.Length; i++)
            {
                ws.Cell(1, i + 1).Value = ImportColumns[i].Key;
                ws.Cell(2, i + 1).Value = ImportColumns[i].Label;
            }
            ws.Range(1, 1, 1, ImportColumns.Length).Style.Font.FontColor = XLColor.Gray;
            ws.Range(1, 1, 1, ImportColumns.Length).Style.Font.FontSize = 9;
            ws.Range(2, 1, 2, ImportColumns.Length).Style.Font.Bold = true;
            ws.Range(2, 1, 2, ImportColumns.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#E8F3F1");
            ws.Column(3).Style.NumberFormat.Format = "yyyy-mm-dd";
            ws.Columns(1, ImportColumns.Length).Width = 22;
            ws.SheetView.FreezeRows(2);
            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return Task.FromResult(ms.ToArray());
        }

        public async Task<ResponseDTO> ImportFile(Stream file, bool apply, int byUserId)
        {
            List<CompletionImportRowDto> rows;
            try
            {
                using var wb = new XLWorkbook(file);
                var ws = wb.Worksheet(1);
                var header = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                var lastCol = ws.Row(1).LastCellUsed()?.Address.ColumnNumber ?? 0;
                for (var c = 1; c <= lastCol; c++)
                {
                    var key = ws.Cell(1, c).GetString().Trim();
                    if (key.Length > 0) header.TryAdd(key, c);
                }
                if (!header.ContainsKey("EmployeeCode") || !header.ContainsKey("CourseCode")) return ResponseDTO.Error("Use the completions template");
                rows = new();
                var last = ws.LastRowUsed()?.RowNumber() ?? 0;
                for (var r = 3; r <= last; r++)
                {
                    string get(string k) => header.TryGetValue(k, out var c) ? ws.Cell(r, c).GetFormattedString().Trim() : "";
                    decimal? num(string k) => header.TryGetValue(k, out var c) && !ws.Cell(r, c).IsEmpty()
                        ? ws.Cell(r, c).DataType == XLDataType.Number ? (decimal)ws.Cell(r, c).GetDouble()
                        : decimal.TryParse(ws.Cell(r, c).GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : -1
                        : null;
                    string? date()
                    {
                        if (!header.TryGetValue("CompletedOn", out var c)) return null;
                        var cell = ws.Cell(r, c);
                        if (cell.DataType == XLDataType.DateTime) return cell.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        if (cell.DataType == XLDataType.Number) return DateTime.FromOADate(cell.GetDouble()).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        return cell.GetString().Trim();
                    }
                    var row = new CompletionImportRowDto
                    {
                        EmployeeCode = get("EmployeeCode"), CourseCode = get("CourseCode"), CompletedOn = date(),
                        Score = num("Score"), Hours = num("Hours"), CertificateNumber = get("CertificateNumber"),
                    };
                    if (string.IsNullOrEmpty(row.EmployeeCode) && string.IsNullOrEmpty(row.CourseCode)) continue;
                    rows.Add(row);
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return ResponseDTO.Error("The file could not be read: use the completions template (.xlsx)");
            }
            return await ImportRows(rows, apply, byUserId, firstRow: 3);
        }

        public Task<ResponseDTO> ImportRows(List<CompletionImportRowDto> rows, bool apply, int byUserId) => ImportRows(rows, apply, byUserId, firstRow: 1);

        /// <summary>
        /// Each row: the employee (by number) and the course (by code or platform code) must exist; a completion
        /// already in the record (same employee, course and date) is skipped. Apply = save the valid rows.
        /// </summary>
        private async Task<ResponseDTO> ImportRows(List<CompletionImportRowDto> rows, bool apply, int byUserId, int firstRow)
        {
            rows ??= new();
            if (rows.Count == 0) return ResponseDTO.Error("No completions in the file");
            if (rows.Count > 5000) return ResponseDTO.Error("At most 5000 completions at once");
            var codes = rows.Select(r => r.EmployeeCode?.Trim()).Where(c => !string.IsNullOrEmpty(c)).Distinct().ToList();
            var users = await _db.Users.AsNoTracking().Where(u => codes.Contains(u.UniqueId!)).Select(u => new { u.Id, u.UniqueId }).ToListAsync();
            var courseCodes = rows.Select(r => r.CourseCode?.Trim()).Where(c => !string.IsNullOrEmpty(c)).Distinct().ToList();
            var courses = await _db.Courses.Where(c => courseCodes.Contains(c.Code) || (c.ExternalCode != null && courseCodes.Contains(c.ExternalCode))).ToListAsync();
            var userIds = users.Select(u => u.Id).ToList();
            var courseIds = courses.Select(c => c.Id).ToList();
            var existing = await _db.LearningRecords.AsNoTracking().Where(r => userIds.Contains(r.UserId) && r.CourseId != null && courseIds.Contains(r.CourseId.Value))
                .Select(r => new { r.UserId, r.CourseId, r.CompletedOn }).ToListAsync();
            var open = await _db.Enrollments.Where(e => userIds.Contains(e.UserId) && courseIds.Contains(e.CourseId) && e.Status == EnrollmentStatus.Enrolled).ToListAsync();

            var result = new CompletionImportResultDto { Total = rows.Count };
            var seen = new HashSet<(int, int, DateTime)>();
            for (var i = 0; i < rows.Count; i++)
            {
                var r = rows[i];
                var line = new CompletionImportResultRowDto { Row = i + firstRow, EmployeeCode = r.EmployeeCode, CourseCode = r.CourseCode };
                result.Rows.Add(line);
                var user = users.FirstOrDefault(u => string.Equals(u.UniqueId, r.EmployeeCode?.Trim(), StringComparison.OrdinalIgnoreCase));
                var code = r.CourseCode?.Trim();
                var course = courses.FirstOrDefault(c => string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase))
                             ?? courses.FirstOrDefault(c => string.Equals(c.ExternalCode, code, StringComparison.OrdinalIgnoreCase));
                var on = PerformanceCore.Date(r.CompletedOn);
                if (user == null) line.Errors.Add($"Employee \"{r.EmployeeCode}\" not found");
                if (course == null) line.Errors.Add($"Course \"{r.CourseCode}\" not found");
                if (on == null) line.Errors.Add("Completion date is required (yyyy-mm-dd)");
                else if (on > DateTime.UtcNow.Date.AddDays(1)) line.Errors.Add("The completion date can't be in the future");
                if (r.Score is < 0 or > 100) line.Errors.Add("The score is 0 to 100");
                if (r.Hours is < 0 or > 2000) line.Errors.Add("Hours are 0 to 2000");
                if (line.Errors.Count > 0) { line.Result = "Error"; result.Failed++; continue; }

                var key = (user!.Id, course!.Id, on!.Value.Date);
                if (!seen.Add(key) || existing.Any(x => x.UserId == user.Id && x.CourseId == course.Id && x.CompletedOn.Date == on.Value.Date))
                {
                    line.Result = "Already recorded";
                    result.Skipped++;
                    continue;
                }
                line.Result = "OK";
                result.Imported++;
                if (!apply) continue;

                // an open enrollment in the course is completed by the import; otherwise a record is added
                var enrollment = open.FirstOrDefault(e => e.UserId == user.Id && e.CourseId == course.Id);
                if (enrollment != null)
                {
                    open.Remove(enrollment);
                    var rec = await LearningCompletion.CompleteAsync(_db, enrollment, course, on.Value, r.Score, r.Hours, r.CertificateNumber, byUserId);
                    rec.Source = LearningRecordSource.Import;
                }
                else
                {
                    _db.LearningRecords.Add(new LearningRecordModel
                    {
                        UserId = user.Id, Type = course.Delivery == CourseDelivery.ELearning ? LearningRecordType.ELearning : LearningRecordType.Course,
                        Source = LearningRecordSource.Import, Title = course.Title, CourseId = course.Id, CompletedOn = on.Value.Date,
                        Hours = r.Hours ?? course.DurationHours, Score = r.Score, CertificateNumber = PerformanceCore.Clean(r.CertificateNumber, 100),
                        ExpiresOn = course.ValidityMonths.HasValue ? on.Value.Date.AddMonths(course.ValidityMonths.Value) : null, CreatedBy = byUserId,
                    });
                    await LearningCompletion.CompleteIdpActivitiesAsync(_db, user.Id, course.Id, on.Value);
                }
            }
            if (apply && result.Imported > 0) await _db.SaveChangesAsync();
            result.Applied = apply && result.Imported > 0;
            return ResponseDTO.Succeeded(apply ? $"{result.Imported} completions imported" : "Checked", result);
        }

        // ================================================================== licenses

        public async Task<ResponseDTO> Licenses(PerfCaller caller, bool team, LicenseState? state, string? search)
        {
            var q = _db.EmployeeDocuments.AsNoTracking().Include(d => d.DocumentType).Where(d => d.DocumentType!.IsProfessionalLicense);
            if (!team) q = q.Where(d => d.UserId == caller.UserId);
            else if (!caller.IsHr)
            {
                var ids = _core.TeamIds(caller.UserId);
                q = q.Where(d => ids.Contains(d.UserId));
            }
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                var users = _db.Users.Where(u => (u.FirstName + " " + u.LastName).Contains(s) || u.UniqueId!.Contains(s)).Select(u => u.Id);
                q = q.Where(d => users.Contains(d.UserId) || d.DocumentType!.Name.Contains(s) || (d.Number != null && d.Number.Contains(s)));
            }
            var docs = await q.OrderBy(d => d.ExpiryDate == null).ThenBy(d => d.ExpiryDate).Take(3000).ToListAsync();
            var people = await _core.PeopleAsync(docs.Select(d => (int?)d.UserId));
            var today = DateTime.UtcNow.Date;
            var list = docs.Select(d =>
            {
                int? left = d.ExpiryDate.HasValue ? (int)(d.ExpiryDate.Value.Date - today).TotalDays : null;
                var st = left == null ? LicenseState.NoExpiry : left < 0 ? LicenseState.Expired : left <= (d.DocumentType?.AlertDaysBefore ?? 30) ? LicenseState.ExpiringSoon : LicenseState.Valid;
                return new LicenseDto
                {
                    DocumentId = d.Id, Employee = PerformanceCore.Person(people, d.UserId), TypeName = d.DocumentType?.Name ?? "", Number = d.Number,
                    Issuer = d.IssuePlace, IssueDate = d.IssueDate, ExpiryDate = d.ExpiryDate, DaysLeft = left, State = st, HasFile = d.FileId != null,
                };
            }).Where(l => state == null || l.State == state).ToList();
            return ResponseDTO.Succeeded(LearningService.Ok, list);
        }

        // ================================================================== my learning, summary, needs

        public async Task<ResponseDTO> MyLearning(PerfCaller caller)
        {
            var enrollments = await _db.Enrollments.AsNoTracking().Include(e => e.Course).Include(e => e.Session)
                .Where(e => e.UserId == caller.UserId && e.Status != EnrollmentStatus.Cancelled && e.Status != EnrollmentStatus.Rejected)
                .OrderByDescending(e => e.Id).Take(300).ToListAsync();
            var records = await _db.LearningRecords.AsNoTracking().Include(r => r.Course).Where(r => r.UserId == caller.UserId)
                .OrderByDescending(r => r.CompletedOn).ToListAsync();
            var licenses = (await Licenses(caller, false, null, null)).Data as List<LicenseDto> ?? new();
            var year = DateTime.UtcNow.Year;
            var dto = new MyLearningDto
            {
                Enrollments = await _learning.EnrollmentDtosAsync(enrollments, caller),
                Mandatory = await LearningPlanService.MandatoryForAsync(_db, caller.UserId),
                Records = await RecordDtosAsync(records),
                Licenses = licenses,
                HoursThisYear = records.Where(r => r.CompletedOn.Year == year).Sum(r => r.Hours),
            };
            return ResponseDTO.Succeeded(LearningService.Ok, dto);
        }

        public async Task<ResponseDTO> Summary(PerfCaller caller)
        {
            var scope = caller.IsHr ? null : await _core.TeamIds(caller.UserId).ToListAsync();
            var today = DateTime.UtcNow.Date;
            var yearStart = new DateTime(today.Year, 1, 1);
            var enr = _db.Enrollments.AsNoTracking().AsQueryable();
            var rec = _db.LearningRecords.AsNoTracking().AsQueryable();
            if (scope != null) { enr = enr.Where(e => scope.Contains(e.UserId)); rec = rec.Where(r => scope.Contains(r.UserId)); }
            var plans = await _db.LearningPlans.AsNoTracking().Include(p => p.Courses).ThenInclude(c => c.Course).Include(p => p.Targets).Where(p => p.IsActive).ToListAsync();
            var mandatory = await LearningPlanService.AssignmentsAsync(_db, plans, scope);
            var licenses = (await Licenses(caller, true, null, null)).Data as List<LicenseDto> ?? new();
            var dto = new LearningSummaryDto
            {
                ActiveCourses = await _db.Courses.CountAsync(c => c.IsActive),
                UpcomingSessions = await _db.CourseSessions.CountAsync(s => s.Status == SessionStatus.Open && s.StartDate >= today),
                PendingRequests = await enr.CountAsync(e => e.Status == EnrollmentStatus.PendingApproval),
                CompletionsThisYear = await rec.CountAsync(r => r.CompletedOn >= yearStart),
                HoursThisYear = await rec.Where(r => r.CompletedOn >= yearStart).SumAsync(r => (decimal?)r.Hours) ?? 0,
                AverageRating = await enr.Where(e => e.FeedbackRating != null).AverageAsync(e => (decimal?)e.FeedbackRating),
                Compliance = mandatory.Count == 0 ? null : decimal.Round(100m * mandatory.Count(m => m.Status == MandatoryStatus.Completed) / mandatory.Count, 1),
                OverdueMandatory = mandatory.Count(m => m.Status is MandatoryStatus.Overdue or MandatoryStatus.Expired),
                LicensesExpiring = licenses.Count(l => l.State == LicenseState.ExpiringSoon),
                LicensesExpired = licenses.Count(l => l.State == LicenseState.Expired),
                CostThisYear = await enr.Where(e => e.Status == EnrollmentStatus.Completed && e.CompletedOn >= yearStart).SumAsync(e => (decimal?)e.Course!.Cost) ?? 0,
            };
            if (dto.AverageRating.HasValue) dto.AverageRating = decimal.Round(dto.AverageRating.Value, 1);
            return ResponseDTO.Succeeded(LearningService.Ok, dto);
        }

        /// <summary>
        /// Course / competency needs of the approved IDPs (activities of type course not done yet), with how many
        /// of those employees are already enrolled or completed the course.
        /// </summary>
        public async Task<ResponseDTO> TrainingNeeds(PerfCaller caller)
        {
            var q = _db.IdpItems.AsNoTracking().Where(i => i.ActivityType == IdpActivityType.Course && i.Idp!.Status == IdpStatus.Approved
                                                      && i.Status != IdpItemStatus.Done && i.Status != IdpItemStatus.Cancelled);
            if (!caller.IsHr)
            {
                var team = _core.TeamIds(caller.UserId);
                q = q.Where(i => team.Contains(i.Idp!.UserId));
            }
            var items = await q.Select(i => new { i.CourseId, i.CompetencyId, i.Idp!.UserId }).ToListAsync();
            var courseIds = items.Where(i => i.CourseId.HasValue).Select(i => i.CourseId!.Value).Distinct().ToList();
            var courses = await _db.Courses.AsNoTracking().Where(c => courseIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Title);
            var compIds = items.Where(i => i.CompetencyId.HasValue).Select(i => i.CompetencyId!.Value).Distinct().ToList();
            var comps = await _db.EvalCompetencies.AsNoTracking().Where(c => compIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name);
            var userIds = items.Select(i => i.UserId).Distinct().ToList();
            var covered = await _db.Enrollments.AsNoTracking().Where(e => courseIds.Contains(e.CourseId) && userIds.Contains(e.UserId)
                    && (e.Status == EnrollmentStatus.PendingApproval || e.Status == EnrollmentStatus.Enrolled || e.Status == EnrollmentStatus.Completed))
                .Select(e => new { e.UserId, e.CourseId }).ToListAsync();
            var people = await _core.PeopleAsync(userIds.Select(u => (int?)u));
            var list = items
                .GroupBy(i => i.CourseId.HasValue ? (i.CourseId, (int?)null) : ((int?)null, i.CompetencyId))
                .Select(g =>
                {
                    var users = g.Select(x => x.UserId).Distinct().ToList();
                    var (courseId, compId) = g.Key;
                    return new TrainingNeedDto
                    {
                        CourseId = courseId,
                        CourseTitle = courseId.HasValue ? courses.GetValueOrDefault(courseId.Value) : null,
                        CompetencyId = compId,
                        CompetencyName = compId.HasValue ? comps.GetValueOrDefault(compId.Value) : null,
                        Employees = users.Count,
                        Covered = courseId.HasValue ? users.Count(u => covered.Any(c => c.UserId == u && c.CourseId == courseId)) : 0,
                        People = users.Select(u => PerformanceCore.Person(people, u)).OrderBy(p => p.Name).ToList(),
                    };
                })
                .OrderByDescending(n => n.Employees - n.Covered).ThenBy(n => n.CourseTitle ?? n.CompetencyName)
                .ToList();
            return ResponseDTO.Succeeded(LearningService.Ok, list);
        }
    }
}
