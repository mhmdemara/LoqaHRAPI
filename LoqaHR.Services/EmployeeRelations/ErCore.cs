using System.Security.Cryptography;
using System.Text;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRelations;
using LoqaHR.Dtos.EmployeeRelations;
using LoqaHR.Dtos.Performance;
using LoqaHR.Services.Employee;
using LoqaHR.Services.Performance;
using LoqaHR.Services.Recruitment;
using LoqaHR.Services.Settings;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.EmployeeRelations
{
    /// <summary>Shared helpers of employee relations: settings, numbers, wages, penalties, letters, files.</summary>
    public class ErCore
    {
        public const string Ok = "Done";
        public AppDbContext Db { get; }
        public PerformanceCore Perf { get; }
        public RecruitmentCore Rec { get; }
        public IRecruitmentFileService Files { get; }
        private readonly ITenantSettings _settings;
        private readonly IEmployeeSalary _salary;

        public ErCore(AppDbContext db, PerformanceCore perf, RecruitmentCore rec, IRecruitmentFileService files, ITenantSettings settings, IEmployeeSalary salary)
        {
            Db = db;
            Perf = perf;
            Rec = rec;
            Files = files;
            _settings = settings;
            _salary = salary;
        }

        public int TenantId => Rec.TenantId;

        public async Task<(int Recurrence, int Appeal, int Validity, int MaxMonthDays, int Reminder)> SettingsAsync()
        {
            var s = await _settings.CurrentAsync();
            return (s.Int(TenantSettingsCatalog.Keys.ErRecurrenceDays), s.Int(TenantSettingsCatalog.Keys.ErAppealDays),
                s.Int(TenantSettingsCatalog.Keys.ErPenaltyValidityDays), s.Int(TenantSettingsCatalog.Keys.ErMaxMonthlyDeductionDays),
                s.Int(TenantSettingsCatalog.Keys.ErPolicyReminderDays));
        }

        public Task<string> NextAsync(string prefix) => Rec.NextNumberAsync(prefix, TenantId);

        public async Task<decimal> DailyWageAsync(int userId, DateTime date) =>
            decimal.Round(await _salary.GetBasicSalaryAsync(userId, date) / 30m, 2);

        /// <summary>Days of wage a penalty takes (for the monthly cap).</summary>
        public static decimal WageDays(PenaltyType type, decimal value) => type switch
        {
            PenaltyType.WagePercent => value / 100m,
            PenaltyType.WageDays or PenaltyType.Suspension => value,
            _ => 0,
        };

        public static decimal Amount(PenaltyType type, decimal value, decimal dailyWage) => decimal.Round(WageDays(type, value) * dailyWage, 2);

        public static string? CheckValue(PenaltyType type, decimal value) => type switch
        {
            PenaltyType.WagePercent when value is <= 0 or > 100 => "The percentage is 1 to 100",
            PenaltyType.WageDays or PenaltyType.Suspension when value is <= 0 or > 5 => "A penalty can't exceed 5 days of wage",
            _ => null,
        };

        public static bool IsActivePenalty(ErPenaltyModel p, DateTime today) => p.Status != PenaltyStatus.Cancelled && p.ExpiresOn >= today;

        /// <summary>Wage days already deducted in the month of <paramref name="date"/> (other penalties).</summary>
        public async Task<decimal> MonthDeductionDaysAsync(int userId, DateTime date, int? exceptId = null)
        {
            var from = new DateTime(date.Year, date.Month, 1);
            var to = from.AddMonths(1);
            var rows = await Db.ErPenalties.AsNoTracking()
                .Where(p => p.UserId == userId && p.Id != exceptId && p.Status != PenaltyStatus.Cancelled && p.EffectiveDate >= from && p.EffectiveDate < to)
                .Select(p => new { p.PenaltyType, p.Value }).ToListAsync();
            return rows.Sum(r => WageDays(r.PenaltyType, r.Value));
        }

        /// <summary>Earlier penalties of the employee for the violation within the recurrence period.</summary>
        public async Task<List<ErPenaltyModel>> PreviousAsync(int userId, int violationId, DateTime date, int recurrenceDays) =>
            await Db.ErPenalties.AsNoTracking().Include(p => p.Violation)
                .Where(p => p.UserId == userId && p.ViolationId == violationId && p.Status != PenaltyStatus.Cancelled && p.EffectiveDate > date.AddDays(-recurrenceDays))
                .OrderBy(p => p.EffectiveDate).ToListAsync();

        // ------------------------------------------------------------------ dtos

        public PerfPersonDto Person(Dictionary<int, PerfPersonDto> people, int id) => PerformanceCore.Person(people, id);

        public static ErPenaltyDto PenaltyDto(ErPenaltyModel p, Dictionary<int, PerfPersonDto> people, int appealDays, ErAppealModel? appeal, string caseNumber, DateTime today)
        {
            var deadline = p.EffectiveDate.Date.AddDays(appealDays);
            return new ErPenaltyDto
            {
                Id = p.Id, PenaltyNumber = p.PenaltyNumber, CaseId = p.CaseId, CaseNumber = caseNumber, Employee = PerformanceCore.Person(people, p.UserId),
                ViolationName = p.Violation?.Name, Occurrence = p.Occurrence, PenaltyType = p.PenaltyType, Value = p.Value, DailyWage = p.DailyWage,
                DeductionAmount = p.DeductionAmount, EffectiveDate = p.EffectiveDate, ExpiresOn = p.ExpiresOn, Status = p.Status,
                IsExpired = p.Status != PenaltyStatus.Cancelled && p.ExpiresOn < today, PayrollStatus = p.PayrollStatus, PayrollPeriod = p.PayrollPeriod,
                PayrollSentAt = p.PayrollSentAt, CancelReason = p.CancelReason, AppealDeadline = deadline,
                CanAppeal = p.Status == PenaltyStatus.Active && today <= deadline && appeal == null,
                Appeal = appeal == null ? null : AppealDto(appeal, p, people),
            };
        }

        public static ErAppealDto AppealDto(ErAppealModel a, ErPenaltyModel p, Dictionary<int, PerfPersonDto> people) => new()
        {
            Id = a.Id, PenaltyId = a.PenaltyId, PenaltyNumber = p.PenaltyNumber, Employee = PerformanceCore.Person(people, a.UserId), Reason = a.Reason,
            Status = a.Status, SubmittedAt = a.CreatedAt, DecisionNote = a.DecisionNote, DecidedAt = a.DecidedAt, OldPenaltyType = a.OldPenaltyType,
            OldValue = a.OldValue, PenaltyType = p.PenaltyType, Value = p.Value, ViolationName = p.Violation?.Name,
        };

        public static ErLetterDto LetterDto(ErLetterModel l, Dictionary<int, PerfPersonDto> people, string? caseNumber, ErSignatureModel? sig) => new()
        {
            Id = l.Id, LetterNumber = l.LetterNumber, Type = l.Type, Employee = PerformanceCore.Person(people, l.UserId), CaseId = l.CaseId, CaseNumber = caseNumber,
            PenaltyId = l.PenaltyId, Subject = l.Subject, Body = l.Body, IssuedByName = PerformanceCore.Name(people, l.IssuedBy), IssuedAt = l.IssuedAt,
            RequiresSignature = l.RequiresSignature, ReadAt = l.ReadAt, SignedAt = l.SignedAt, RefusedAt = l.RefusedAt, RefusalNote = l.RefusalNote,
            Signature = sig == null ? null : new ErSignatureDto
            {
                SignedAt = sig.SignedAt, DocumentHash = sig.DocumentHash, IpAddress = sig.IpAddress, Channel = sig.Channel,
                IsValid = sig.DocumentHash == Hash(LetterText(l)),
            },
        };

        public async Task<List<ErLetterDto>> LettersAsync(IQueryable<ErLetterModel> q)
        {
            var rows = await q.AsNoTracking().OrderByDescending(l => l.IssuedAt).ToListAsync();
            var people = await Perf.PeopleAsync(rows.SelectMany(l => new int?[] { l.UserId, l.IssuedBy }));
            var caseIds = rows.Where(l => l.CaseId.HasValue).Select(l => l.CaseId!.Value).Distinct().ToList();
            var cases = await Db.ErCases.AsNoTracking().Where(c => caseIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.CaseNumber);
            var sigIds = rows.Where(l => l.SignatureId.HasValue).Select(l => l.SignatureId!.Value).ToList();
            var sigs = await Db.ErSignatures.AsNoTracking().Where(s => sigIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id);
            return rows.Select(l => LetterDto(l, people, l.CaseId.HasValue ? cases.GetValueOrDefault(l.CaseId.Value) : null,
                l.SignatureId.HasValue ? sigs.GetValueOrDefault(l.SignatureId.Value) : null)).ToList();
        }

        // ------------------------------------------------------------------ letters

        public static string LetterText(ErLetterModel l) => l.Subject + "\n" + l.Body;
        public static string PolicyText(ErPolicyModel p) => p.Title + "\n" + p.Content + "\nv" + p.Version;

        public static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

        /// <summary>Fills {{Placeholders}} of a template for an employee (and a case / penalty).</summary>
        public async Task<(string Subject, string Body)> RenderAsync(string subject, string body, int userId, ErCaseModel? c, ErPenaltyModel? p)
        {
            var u = await Db.Users.AsNoTracking().Where(x => x.Id == userId)
                .Select(x => new { Name = (x.FirstName + " " + (x.LastName ?? "")).Trim(), x.UniqueId, x.JobName, x.DepartmentCode }).FirstOrDefaultAsync();
            var company = await Db.Tenants.IgnoreQueryFilters().Where(t => t.Id == TenantId).Select(t => t.Name).FirstOrDefaultAsync();
            var dept = u?.DepartmentCode == null ? null : await Db.Departments.Where(d => d.Code == u.DepartmentCode).Select(d => d.Name).FirstOrDefaultAsync();
            ErSessionModel? session = null;
            string? violation = null;
            if (c != null)
            {
                session = await Db.ErSessions.AsNoTracking().Where(s => s.CaseId == c.Id).OrderByDescending(s => s.SessionAt).FirstOrDefaultAsync();
                var vid = p?.ViolationId ?? c.ViolationId;
                violation = vid.HasValue ? await Db.Violations.Where(v => v.Id == vid).Select(v => v.Name).FirstOrDefaultAsync() : null;
                violation ??= c.Description.Length > 200 ? c.Description[..200] + "…" : c.Description;
            }
            var (_, appeal, _, _, _) = await SettingsAsync();
            var map = new Dictionary<string, string?>
            {
                ["EmployeeName"] = u?.Name, ["EmployeeCode"] = u?.UniqueId, ["JobTitle"] = u?.JobName, ["Department"] = dept ?? u?.DepartmentCode,
                ["Date"] = DateTime.Now.ToString("yyyy-MM-dd"), ["CompanyName"] = company, ["CaseNumber"] = c?.CaseNumber,
                ["IncidentDate"] = c?.IncidentDate.ToString("yyyy-MM-dd"), ["Violation"] = violation,
                ["SessionDate"] = session?.SessionAt.ToString("yyyy-MM-dd HH:mm"), ["SessionLocation"] = session?.Location,
                ["Penalty"] = p == null ? null : ErDefaults.PenaltyText(p.PenaltyType, p.Value), ["PenaltyNumber"] = p?.PenaltyNumber,
                ["Occurrence"] = p?.Occurrence.ToString(), ["AppealDays"] = appeal.ToString(),
            };
            string Fill(string s)
            {
                foreach (var (k, v) in map) s = s.Replace("{{" + k + "}}", string.IsNullOrWhiteSpace(v) ? "—" : v);
                return s;
            }
            return (Fill(subject), Fill(body));
        }

        public async Task<ErLetterModel> IssueAsync(ErLetterType type, int userId, string subject, string body, bool sign, int issuedBy, int? caseId, int? penaltyId)
        {
            var l = new ErLetterModel
            {
                LetterNumber = await NextAsync("LTR"), Type = type, UserId = userId, CaseId = caseId, PenaltyId = penaltyId,
                Subject = subject.Length > 300 ? subject[..300] : subject, Body = body.Length > 10000 ? body[..10000] : body,
                IssuedBy = issuedBy, IssuedAt = DateTime.UtcNow, RequiresSignature = sign, CreatedBy = issuedBy,
            };
            Db.ErLetters.Add(l);
            return l;
        }

        public async Task<ErLetterModel?> IssueFromTemplateAsync(ErLetterType type, int userId, ErCaseModel? c, ErPenaltyModel? p, int issuedBy)
        {
            var t = await Db.ErLetterTemplates.AsNoTracking().Where(x => x.Type == type && x.IsActive).OrderBy(x => x.Id).FirstOrDefaultAsync();
            if (t == null) return null;
            var (subject, body) = await RenderAsync(t.Subject, t.Body, userId, c, p);
            return await IssueAsync(type, userId, subject, body, t.RequiresSignature, issuedBy, c?.Id, p?.Id);
        }

        // ------------------------------------------------------------------ files

        public async Task<List<ErFileDto>> FilesAsync(RecruitmentEntity entity, int id) =>
            await Db.RecruitmentFiles.AsNoTracking().Where(f => f.Entity == entity && f.EntityId == id && !f.IsDeleted)
                .OrderBy(f => f.CreatedAt).Select(f => new ErFileDto { Id = f.Id, FileName = f.FileName, SizeBytes = f.SizeBytes, UploadedAt = f.CreatedAt }).ToListAsync();

        /// <summary>Active HR / admin users (notifications to HR).</summary>
        public async Task<List<int>> HrUserIdsAsync() =>
            await (from ur in Db.UserRoles
                   join r in Db.Roles on ur.RoleId equals r.Id
                   join u in Db.Users on ur.UserId equals u.Id
                   where (r.Name == "hr" || r.Name == "admin") && u.Status == UserStatus.Active
                   select ur.UserId).Distinct().ToListAsync();

        public async Task NotifyHrAsync(string ar, string en, int? except = null)
        {
            foreach (var id in (await HrUserIdsAsync()).Where(i => i != except)) await NotifyAsync(id, ar, en);
        }

        public static ResponseDTO Fail(List<string> errors) => PerformanceCore.Fail(errors);
        public static string? Clean(string? v, int max) => PerformanceCore.Clean(v, max);
        public static DateTime? Date(string? v) => PerformanceCore.Date(v);
        public Task NotifyAsync(int? userId, string ar, string en) => Perf.NotifyAsync(userId, ar, en);
    }
}
