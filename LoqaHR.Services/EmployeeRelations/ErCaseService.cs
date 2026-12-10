using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRelations;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.EmployeeRelations;
using LoqaHR.Services.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.EmployeeRelations
{
    /// <summary>
    /// Disciplinary cases. A manager reports a violation of a team member (HR anyone); HR opens the
    /// investigation and names the investigator, who records the sessions (with a summons letter) and the
    /// employee answers in writing. HR decides: no violation, or the penalty of the list for the
    /// occurrence (recurrence period), within the monthly deduction cap. Reporters see the status only.
    /// </summary>
    public interface IErCaseService
    {
        Task<ResponseDTO> Cases(PerfCaller caller, ErCaseStatus? status, string? search, int? userId);
        Task<ResponseDTO> Case(int id, PerfCaller caller);
        Task<ResponseDTO> Report(ReportCaseDto dto, PerfCaller caller);
        Task<ResponseDTO> StartInvestigation(StartInvestigationDto dto, PerfCaller caller);
        Task<ResponseDTO> SaveSession(SaveSessionDto dto, PerfCaller caller);
        Task<ResponseDTO> DeleteSession(int id, PerfCaller caller);
        Task<ResponseDTO> Statement(StatementDto dto, int userId);
        Task<ResponseDTO> Suggest(int caseId, int? violationId, string? date, PerfCaller caller);
        Task<ResponseDTO> Decide(DecideCaseDto dto, PerfCaller caller);
        Task<ResponseDTO> Dismiss(DismissCaseDto dto, PerfCaller caller);
        Task<ResponseDTO> UploadFile(int caseId, Stream content, string fileName, long length, PerfCaller caller);
        Task<(RecruitmentFileModel File, Stream Content)?> Download(int fileId, PerfCaller caller);
        Task<ResponseDTO> Summary();
    }

    public class ErCaseService : IErCaseService
    {
        private readonly ErCore _core;
        public ErCaseService(ErCore core) => _core = core;

        private static bool CanManage(ErCaseModel c, PerfCaller caller) => caller.IsHr || c.InvestigatorId == caller.UserId;

        public async Task<ResponseDTO> Cases(PerfCaller caller, ErCaseStatus? status, string? search, int? userId)
        {
            var q = _core.Db.ErCases.AsNoTracking().Include(c => c.Violation).AsQueryable();
            if (!caller.IsHr) q = q.Where(c => c.InvestigatorId == caller.UserId || c.ReportedBy == caller.UserId);
            if (status.HasValue) q = q.Where(c => c.Status == status);
            if (userId.HasValue) q = q.Where(c => c.UserId == userId);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                q = q.Where(c => c.CaseNumber.Contains(s) || (c.User!.FirstName + " " + c.User.LastName).Contains(s) || c.User.UniqueId!.Contains(s));
            }
            var rows = await q.OrderBy(c => c.Status == ErCaseStatus.Decided || c.Status == ErCaseStatus.Dismissed).ThenByDescending(c => c.Id).Take(500).ToListAsync();
            var people = await _core.Perf.PeopleAsync(rows.SelectMany(c => new int?[] { c.UserId, c.ReportedBy, c.InvestigatorId }));
            var today = DateTime.Now.Date;
            return ResponseDTO.Succeeded(ErCore.Ok, rows.Select(c => Dto(c, people, CanManage(c, caller), caller.IsHr, today)).ToList());
        }

        private static ErCaseDto Dto(ErCaseModel c, Dictionary<int, LoqaHR.Dtos.Performance.PerfPersonDto> people, bool full, bool isHr, DateTime today) => new()
        {
            Id = c.Id, CaseNumber = c.CaseNumber, Employee = PerformanceCore.Person(people, c.UserId), ViolationId = c.ViolationId, ViolationCode = c.Violation?.Code,
            ViolationName = c.Violation?.Name, IncidentDate = c.IncidentDate, Source = c.Source, ReportedByName = PerformanceCore.Name(people, c.ReportedBy),
            ReportedAt = c.CreatedAt, Description = c.Description, Status = c.Status, InvestigatorId = full ? c.InvestigatorId : null,
            InvestigatorName = PerformanceCore.Name(people, c.InvestigatorId), InvestigationStartedAt = c.InvestigationStartedAt,
            EmployeeStatement = full ? c.EmployeeStatement : null, StatementAt = c.StatementAt, Outcome = c.Outcome,
            DecisionNote = full ? c.DecisionNote : null, DecidedAt = c.DecidedAt, ComplaintId = full ? c.ComplaintId : null,
            DaysSinceIncident = (int)(today - c.IncidentDate.Date).TotalDays, CanManage = full, CanDecide = isHr,
        };

        public async Task<ResponseDTO> Case(int id, PerfCaller caller)
        {
            var c = await _core.Db.ErCases.AsNoTracking().Include(x => x.Violation).Include(x => x.Sessions).FirstOrDefaultAsync(x => x.Id == id);
            if (c == null || !(CanManage(c, caller) || c.ReportedBy == caller.UserId)) return ResponseDTO.Error("Case not found");
            var full = CanManage(c, caller);
            var people = await _core.Perf.PeopleAsync(new int?[] { c.UserId, c.ReportedBy, c.InvestigatorId });
            var (_, appealDays, _, _, _) = await _core.SettingsAsync();
            var today = DateTime.Now.Date;
            var dto = Dto(c, people, full, caller.IsHr, today);
            if (full)
            {
                dto.Sessions = c.Sessions.OrderBy(s => s.SessionAt).Select(s => new ErSessionDto
                {
                    Id = s.Id, SessionAt = s.SessionAt, Location = s.Location, Attendees = s.Attendees, Minutes = s.Minutes, EmployeeAttended = s.EmployeeAttended,
                }).ToList();
                dto.Files = await _core.FilesAsync(RecruitmentEntity.ErCase, c.Id);
                dto.Letters = await _core.LettersAsync(_core.Db.ErLetters.Where(l => l.CaseId == c.Id));
                var p = await _core.Db.ErPenalties.AsNoTracking().Include(x => x.Violation).FirstOrDefaultAsync(x => x.CaseId == c.Id);
                if (p != null)
                {
                    var appeal = await _core.Db.ErAppeals.AsNoTracking().Where(a => a.PenaltyId == p.Id && a.Status != AppealStatus.Withdrawn).OrderByDescending(a => a.Id).FirstOrDefaultAsync();
                    dto.Penalty = ErCore.PenaltyDto(p, people, appealDays, appeal, c.CaseNumber, today);
                }
            }
            return ResponseDTO.Succeeded(ErCore.Ok, dto);
        }

        public async Task<ResponseDTO> Report(ReportCaseDto dto, PerfCaller caller)
        {
            var errors = new List<string>();
            if (!await _core.Perf.CanManageAsync(caller, dto.UserId)) errors.Add("You can report your team members only");
            var description = ErCore.Clean(dto.Description, 3000);
            if (description == null) errors.Add("Describe what happened");
            var date = ErCore.Date(dto.IncidentDate) ?? DateTime.Now.Date;
            if (date > DateTime.Now.Date) errors.Add("The incident date can't be in the future");
            if (dto.ViolationId.HasValue && !await _core.Db.Violations.AnyAsync(v => v.Id == dto.ViolationId && v.IsActive)) errors.Add("Violation not found");
            if (errors.Count > 0) return ErCore.Fail(errors);
            var c = new ErCaseModel
            {
                CaseNumber = await _core.NextAsync("ER"), UserId = dto.UserId, ViolationId = dto.ViolationId, IncidentDate = date,
                Source = caller.IsHr ? ErCaseSource.Hr : ErCaseSource.Manager, ReportedBy = caller.UserId, Description = description!, CreatedBy = caller.UserId,
            };
            _core.Db.ErCases.Add(c);
            await _core.Db.SaveChangesAsync();
            await _core.NotifyHrAsync($"بلاغ مخالفة جديد {c.CaseNumber}", $"New violation report {c.CaseNumber}", caller.UserId);
            return ResponseDTO.Succeeded("Reported", new { c.Id, c.CaseNumber });
        }

        public async Task<ResponseDTO> StartInvestigation(StartInvestigationDto dto, PerfCaller caller)
        {
            if (!caller.IsHr) return ResponseDTO.Error("HR opens investigations");
            var c = await _core.Db.ErCases.FirstOrDefaultAsync(x => x.Id == dto.CaseId);
            if (c == null) return ResponseDTO.Error("Case not found");
            if (c.Status is ErCaseStatus.Decided or ErCaseStatus.Dismissed) return ResponseDTO.Error("The case is closed");
            var investigator = dto.InvestigatorId ?? caller.UserId;
            if (investigator == c.UserId) return ResponseDTO.Error("The employee can't investigate his own case");
            if (!await _core.Db.Users.AnyAsync(u => u.Id == investigator && u.Status == UserStatus.Active)) return ResponseDTO.Error("Investigator not found");
            if (dto.ViolationId.HasValue && !await _core.Db.Violations.AnyAsync(v => v.Id == dto.ViolationId)) return ResponseDTO.Error("Violation not found");
            c.InvestigatorId = investigator;
            if (dto.ViolationId.HasValue) c.ViolationId = dto.ViolationId;
            if (c.Status == ErCaseStatus.Reported)
            {
                c.Status = ErCaseStatus.UnderInvestigation;
                c.InvestigationStartedAt = DateTime.UtcNow;
            }
            c.UpdatedBy = caller.UserId;
            await _core.Db.SaveChangesAsync();
            if (investigator != caller.UserId)
                await _core.NotifyAsync(investigator, $"تم تكليفك بالتحقيق في القضية {c.CaseNumber}", $"You were named investigator of case {c.CaseNumber}");
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> SaveSession(SaveSessionDto dto, PerfCaller caller)
        {
            var c = await _core.Db.ErCases.FirstOrDefaultAsync(x => x.Id == dto.CaseId);
            if (c == null || !CanManage(c, caller)) return ResponseDTO.Error("Case not found");
            if (c.Status != ErCaseStatus.UnderInvestigation) return ResponseDTO.Error("Open the investigation first");
            var at = DateTime.TryParse(dto.SessionAt, out var d) ? d : (DateTime?)null;
            if (at == null) return ResponseDTO.Error("Session date and time are required");
            ErSessionModel s;
            if (dto.Id > 0)
            {
                var found = await _core.Db.ErSessions.FirstOrDefaultAsync(x => x.Id == dto.Id && x.CaseId == c.Id);
                if (found == null) return ResponseDTO.Error("Session not found");
                s = found;
            }
            else
            {
                s = new ErSessionModel { CaseId = c.Id, CreatedBy = caller.UserId };
                _core.Db.ErSessions.Add(s);
            }
            s.SessionAt = at.Value;
            s.Location = ErCore.Clean(dto.Location, 200);
            s.Attendees = ErCore.Clean(dto.Attendees, 500);
            s.Minutes = ErCore.Clean(dto.Minutes, 8000);
            s.EmployeeAttended = dto.EmployeeAttended;
            s.UpdatedBy = caller.UserId;
            await _core.Db.SaveChangesAsync();
            if (dto.Id == 0 && dto.IssueSummons)
            {
                var letter = await _core.IssueFromTemplateAsync(ErLetterType.InvestigationSummons, c.UserId, c, null, caller.UserId);
                if (letter == null) return ResponseDTO.Error("Session saved, but there is no active summons template: add it in the setup");
                await _core.Db.SaveChangesAsync();
                await _core.NotifyAsync(c.UserId, $"استدعاء للتحقيق في {s.SessionAt:yyyy-MM-dd HH:mm}", $"Investigation summons on {s.SessionAt:yyyy-MM-dd HH:mm}");
            }
            return ResponseDTO.Succeeded("Saved", s.Id);
        }

        public async Task<ResponseDTO> DeleteSession(int id, PerfCaller caller)
        {
            var s = await _core.Db.ErSessions.Include(x => x.Case).FirstOrDefaultAsync(x => x.Id == id);
            if (s == null || !CanManage(s.Case!, caller)) return ResponseDTO.Error("Session not found");
            if (s.Case!.Status != ErCaseStatus.UnderInvestigation) return ResponseDTO.Error("The case is closed");
            _core.Db.ErSessions.Remove(s);
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        /// <summary>The employee's written answer while the investigation is open.</summary>
        public async Task<ResponseDTO> Statement(StatementDto dto, int userId)
        {
            var c = await _core.Db.ErCases.FirstOrDefaultAsync(x => x.Id == dto.CaseId && x.UserId == userId);
            if (c == null) return ResponseDTO.Error("Case not found");
            if (c.Status != ErCaseStatus.UnderInvestigation) return ResponseDTO.Error("The investigation is closed");
            var text = ErCore.Clean(dto.Statement, 4000);
            if (text == null) return ResponseDTO.Error("Write your statement");
            c.EmployeeStatement = text;
            c.StatementAt = DateTime.UtcNow;
            c.UpdatedBy = userId;
            await _core.Db.SaveChangesAsync();
            await _core.NotifyAsync(c.InvestigatorId, $"وصل رد الموظف في القضية {c.CaseNumber}", $"The employee answered in case {c.CaseNumber}");
            return ResponseDTO.Succeeded("Sent");
        }

        public async Task<ResponseDTO> Suggest(int caseId, int? violationId, string? date, PerfCaller caller)
        {
            var c = await _core.Db.ErCases.AsNoTracking().FirstOrDefaultAsync(x => x.Id == caseId);
            if (c == null || !CanManage(c, caller)) return ResponseDTO.Error("Case not found");
            var vid = violationId ?? c.ViolationId;
            var when = ErCore.Date(date) ?? DateTime.Now.Date;
            var (recurrence, appealDays, _, maxDays, _) = await _core.SettingsAsync();
            var dto = new PenaltySuggestionDto { DailyWage = await _core.DailyWageAsync(c.UserId, when), MaxMonthlyDeductionDays = maxDays };
            dto.MonthDeductionDays = await _core.MonthDeductionDaysAsync(c.UserId, when);
            if (vid.HasValue)
            {
                var previous = await _core.PreviousAsync(c.UserId, vid.Value, when, recurrence);
                var people = await _core.Perf.PeopleAsync(new int?[] { c.UserId });
                var today = DateTime.Now.Date;
                dto.Previous = previous.Select(p => ErCore.PenaltyDto(p, people, appealDays, null, "", today)).ToList();
                dto.Occurrence = previous.Count + 1;
                var steps = await _core.Db.ViolationPenaltySteps.AsNoTracking().Where(s => s.ViolationId == vid).OrderBy(s => s.Occurrence).ToListAsync();
                var step = steps.LastOrDefault(s => s.Occurrence <= dto.Occurrence) ?? steps.FirstOrDefault();
                if (step != null)
                {
                    dto.PenaltyType = step.PenaltyType;
                    dto.Value = step.Value;
                    dto.DeductionAmount = ErCore.Amount(step.PenaltyType, step.Value, dto.DailyWage);
                }
            }
            return ResponseDTO.Succeeded(ErCore.Ok, dto);
        }

        public async Task<ResponseDTO> Decide(DecideCaseDto dto, PerfCaller caller)
        {
            if (!caller.IsHr) return ResponseDTO.Error("HR decides the case");
            var c = await _core.Db.ErCases.FirstOrDefaultAsync(x => x.Id == dto.CaseId);
            if (c == null) return ResponseDTO.Error("Case not found");
            if (c.Status != ErCaseStatus.UnderInvestigation) return ResponseDTO.Error("Only a case under investigation can be decided");
            if (!Enum.IsDefined(dto.Outcome)) return ResponseDTO.Error("Invalid decision");
            var note = ErCore.Clean(dto.Note, 3000);
            ErPenaltyModel? penalty = null;
            if (dto.Outcome == ErOutcome.Penalty)
            {
                var errors = new List<string>();
                var vid = dto.ViolationId ?? c.ViolationId;
                if (vid == null || !await _core.Db.Violations.AnyAsync(v => v.Id == vid)) errors.Add("Choose the violation");
                if (dto.PenaltyType == null || !Enum.IsDefined(dto.PenaltyType.Value)) errors.Add("Choose the penalty");
                var type = dto.PenaltyType ?? PenaltyType.Warning;
                var value = ErSetupService.NeedsValue(type) ? dto.Value ?? 0 : 0;
                var e = ErCore.CheckValue(type, value);
                if (e != null) errors.Add(e);
                // the investigation must give the employee a chance to answer (law art. 71)
                if (string.IsNullOrWhiteSpace(c.EmployeeStatement) && !await _core.Db.ErSessions.AnyAsync(s => s.CaseId == c.Id))
                    errors.Add("Record a session or the employee's statement before a penalty");
                var effective = ErCore.Date(dto.EffectiveDate) ?? DateTime.Now.Date;
                var (recurrence, _, validity, maxDays, _) = await _core.SettingsAsync();
                if (errors.Count == 0)
                {
                    var month = await _core.MonthDeductionDaysAsync(c.UserId, effective);
                    var days = ErCore.WageDays(type, value);
                    if (days > 0 && month + days > maxDays)
                        errors.Add($"Deductions of the month would reach {month + days:0.##} days of wage (limit {maxDays}): choose another date or penalty");
                }
                if (errors.Count > 0) return ErCore.Fail(errors);

                var previous = await _core.PreviousAsync(c.UserId, vid!.Value, effective, recurrence);
                var wage = await _core.DailyWageAsync(c.UserId, effective);
                var amount = ErCore.Amount(type, value, wage);
                penalty = new ErPenaltyModel
                {
                    PenaltyNumber = await _core.NextAsync("PEN"), CaseId = c.Id, UserId = c.UserId, ViolationId = vid, Occurrence = previous.Count + 1,
                    PenaltyType = type, Value = value, DailyWage = wage, DeductionAmount = amount, EffectiveDate = effective,
                    ExpiresOn = effective.AddDays(validity), PayrollStatus = amount > 0 ? PayrollStatus.Pending : PayrollStatus.NotApplicable,
                    PayrollPeriod = amount > 0 ? effective.ToString("yyyy-MM") : null, IssuedBy = caller.UserId, CreatedBy = caller.UserId,
                };
                _core.Db.ErPenalties.Add(penalty);
                c.ViolationId = vid;
            }
            c.Outcome = dto.Outcome;
            c.DecisionNote = note;
            c.DecidedBy = caller.UserId;
            c.DecidedAt = DateTime.UtcNow;
            c.Status = ErCaseStatus.Decided;
            c.UpdatedBy = caller.UserId;
            await _core.Db.SaveChangesAsync();

            if (penalty != null)
            {
                if (dto.IssueLetter && await _core.IssueFromTemplateAsync(ErLetterType.PenaltyNotice, c.UserId, c, penalty, caller.UserId) != null)
                    await _core.Db.SaveChangesAsync();
                await _core.NotifyAsync(c.UserId, $"صدر قرار في القضية {c.CaseNumber}: {ErDefaults.PenaltyText(penalty.PenaltyType, penalty.Value)}",
                    $"A decision was issued in case {c.CaseNumber}");
            }
            else await _core.NotifyAsync(c.UserId, $"أُغلقت القضية {c.CaseNumber} دون جزاء", $"Case {c.CaseNumber} was closed with no penalty");
            if (c.ReportedBy != caller.UserId)
                await _core.NotifyAsync(c.ReportedBy, $"صدر قرار في البلاغ {c.CaseNumber}", $"A decision was made on report {c.CaseNumber}");
            return ResponseDTO.Succeeded("Saved", penalty?.Id);
        }

        public async Task<ResponseDTO> Dismiss(DismissCaseDto dto, PerfCaller caller)
        {
            if (!caller.IsHr) return ResponseDTO.Error("HR files the case");
            var c = await _core.Db.ErCases.FirstOrDefaultAsync(x => x.Id == dto.CaseId);
            if (c == null) return ResponseDTO.Error("Case not found");
            if (c.Status is ErCaseStatus.Decided or ErCaseStatus.Dismissed) return ResponseDTO.Error("The case is closed");
            var reason = ErCore.Clean(dto.Reason, 3000);
            if (reason == null) return ResponseDTO.Error("Write the reason");
            c.Status = ErCaseStatus.Dismissed;
            c.DecisionNote = reason;
            c.DecidedBy = caller.UserId;
            c.DecidedAt = DateTime.UtcNow;
            c.UpdatedBy = caller.UserId;
            await _core.Db.SaveChangesAsync();
            if (c.ReportedBy != caller.UserId)
                await _core.NotifyAsync(c.ReportedBy, $"تم حفظ البلاغ {c.CaseNumber}", $"Report {c.CaseNumber} was filed");
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> UploadFile(int caseId, Stream content, string fileName, long length, PerfCaller caller)
        {
            var c = await _core.Db.ErCases.FirstOrDefaultAsync(x => x.Id == caseId);
            if (c == null || !CanManage(c, caller)) return ResponseDTO.Error("Case not found");
            var saved = await _core.Files.SaveAsync(RecruitmentEntity.ErCase, c.Id, RecruitmentFileCategory.Other, content, fileName, length, c.TenantId, caller.UserId, null);
            if (!saved.Ok) return ResponseDTO.Error(saved.Error ?? "Upload failed");
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Uploaded");
        }

        public async Task<(RecruitmentFileModel File, Stream Content)?> Download(int fileId, PerfCaller caller)
        {
            var f = await _core.Db.RecruitmentFiles.FirstOrDefaultAsync(x => x.Id == fileId && !x.IsDeleted
                && (x.Entity == RecruitmentEntity.ErCase || x.Entity == RecruitmentEntity.ErPolicy));
            if (f == null) return null;
            if (f.Entity == RecruitmentEntity.ErCase)
            {
                var c = await _core.Db.ErCases.AsNoTracking().FirstOrDefaultAsync(x => x.Id == f.EntityId);
                if (c == null || !CanManage(c, caller)) return null;
            }
            else if (!caller.IsHr)
            {
                // a policy file: every employee of a published policy
                var published = await _core.Db.ErPolicies.AnyAsync(p => p.Id == f.EntityId && p.FileId == f.Id && p.Status == PolicyStatus.Published);
                if (!published) return null;
            }
            return await _core.Files.OpenAsync(f);
        }

        public async Task<ResponseDTO> Summary()
        {
            var today = DateTime.Now.Date;
            var old = today.AddDays(-30);
            var db = _core.Db;
            var dto = new ErSummaryDto
            {
                Reported = await db.ErCases.CountAsync(c => c.Status == ErCaseStatus.Reported),
                UnderInvestigation = await db.ErCases.CountAsync(c => c.Status == ErCaseStatus.UnderInvestigation),
                OldCases = await db.ErCases.CountAsync(c => (c.Status == ErCaseStatus.Reported || c.Status == ErCaseStatus.UnderInvestigation) && c.CreatedAt < old),
                ActivePenalties = await db.ErPenalties.CountAsync(p => p.Status != PenaltyStatus.Cancelled && p.ExpiresOn >= today),
                OpenAppeals = await db.ErAppeals.CountAsync(a => a.Status == AppealStatus.Submitted),
                OpenComplaints = await db.ErComplaints.CountAsync(c => c.Status == ComplaintStatus.Submitted || c.Status == ComplaintStatus.InReview),
                PayrollPending = await db.ErPenalties.CountAsync(p => p.PayrollStatus == PayrollStatus.Pending && p.Status != PenaltyStatus.Cancelled),
                PayrollPendingAmount = await db.ErPenalties.Where(p => p.PayrollStatus == PayrollStatus.Pending && p.Status != PenaltyStatus.Cancelled).SumAsync(p => (decimal?)p.DeductionAmount) ?? 0,
                LettersToSign = await db.ErLetters.CountAsync(l => l.RequiresSignature && l.SignedAt == null && l.RefusedAt == null),
            };
            dto.OpenCases = dto.Reported + dto.UnderInvestigation;
            foreach (var p in await db.ErPolicies.AsNoTracking().Where(p => p.Status == PolicyStatus.Published && p.RequiresAcknowledgement).ToListAsync())
            {
                var targets = ErPolicyService.Targets(db, p);
                if (await targets.AnyAsync(u => !db.ErPolicyAcks.Any(a => a.PolicyId == p.Id && a.Version == p.Version && a.UserId == u))) dto.PoliciesPendingAcks++;
            }
            var yearStart = new DateTime(today.Year, 1, 1);
            dto.ByViolation = (await db.ErPenalties.Where(p => p.EffectiveDate >= yearStart && p.Status != PenaltyStatus.Cancelled && p.ViolationId != null)
                    .GroupBy(p => p.Violation!.Name).Select(g => new { g.Key, N = g.Count() }).ToListAsync())
                .OrderByDescending(x => x.N).Take(8).Select(x => new CountDto { Name = x.Key, Count = x.N }).ToList();
            return ResponseDTO.Succeeded(ErCore.Ok, dto);
        }
    }
}
