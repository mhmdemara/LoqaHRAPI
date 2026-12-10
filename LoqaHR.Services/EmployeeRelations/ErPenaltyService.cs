using ClosedXML.Excel;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.EmployeeRelations;
using LoqaHR.Dtos.EmployeeRelations;
using LoqaHR.Services.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.EmployeeRelations
{
    /// <summary>
    /// Penalties, appeals and the payroll deductions. The employee may appeal within the appeal period;
    /// HR upholds, reduces or cancels. Deductions are ready for payroll once the appeal period passed and
    /// no appeal is open; HR exports them (Excel, per period) and marks them sent.
    /// </summary>
    public interface IErPenaltyService
    {
        Task<ResponseDTO> Penalties(PerfCaller caller, int? userId, bool activeOnly, string? search);
        Task<List<ErPenaltyDto>> ForUserAsync(int userId);
        Task<ResponseDTO> Cancel(CancelPenaltyDto dto, int userId);
        Task<ResponseDTO> SubmitAppeal(SubmitAppealDto dto, int userId);
        Task<ResponseDTO> WithdrawAppeal(int appealId, int userId);
        Task<ResponseDTO> Appeals(AppealStatus? status);
        Task<ResponseDTO> DecideAppeal(DecideAppealDto dto, int userId);
        Task<ResponseDTO> Payroll(string? period, PayrollStatus? status);
        Task<byte[]> PayrollExcel(string? period);
        Task<ResponseDTO> MarkSent(MarkPayrollDto dto, int userId);
    }

    public class ErPenaltyService : IErPenaltyService
    {
        private readonly ErCore _core;
        public ErPenaltyService(ErCore core) => _core = core;

        private async Task<List<ErPenaltyDto>> DtosAsync(List<ErPenaltyModel> rows)
        {
            var (_, appealDays, _, _, _) = await _core.SettingsAsync();
            var ids = rows.Select(p => p.Id).ToList();
            var appeals = (await _core.Db.ErAppeals.AsNoTracking().Where(a => ids.Contains(a.PenaltyId) && a.Status != AppealStatus.Withdrawn).ToListAsync())
                .GroupBy(a => a.PenaltyId).ToDictionary(g => g.Key, g => g.OrderByDescending(a => a.Id).First());
            var caseIds = rows.Select(p => p.CaseId).Distinct().ToList();
            var cases = await _core.Db.ErCases.AsNoTracking().Where(c => caseIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.CaseNumber);
            var people = await _core.Perf.PeopleAsync(rows.Select(p => (int?)p.UserId));
            var today = DateTime.Now.Date;
            return rows.Select(p => ErCore.PenaltyDto(p, people, appealDays, appeals.GetValueOrDefault(p.Id), cases.GetValueOrDefault(p.CaseId) ?? "", today)).ToList();
        }

        public async Task<List<ErPenaltyDto>> ForUserAsync(int userId) =>
            await DtosAsync(await _core.Db.ErPenalties.AsNoTracking().Include(p => p.Violation).Where(p => p.UserId == userId).OrderByDescending(p => p.EffectiveDate).ToListAsync());

        public async Task<ResponseDTO> Penalties(PerfCaller caller, int? userId, bool activeOnly, string? search)
        {
            var q = _core.Db.ErPenalties.AsNoTracking().Include(p => p.Violation).AsQueryable();
            if (!caller.IsHr)
            {
                // a manager sees the active record of his team
                var team = _core.Perf.TeamIds(caller.UserId);
                q = q.Where(p => team.Contains(p.UserId));
                activeOnly = true;
            }
            if (userId.HasValue) q = q.Where(p => p.UserId == userId);
            var today = DateTime.Now.Date;
            if (activeOnly) q = q.Where(p => p.Status != PenaltyStatus.Cancelled && p.ExpiresOn >= today);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                q = q.Where(p => p.PenaltyNumber.Contains(s) || (p.User!.FirstName + " " + p.User.LastName).Contains(s) || p.User.UniqueId!.Contains(s));
            }
            var list = await DtosAsync(await q.OrderByDescending(p => p.EffectiveDate).ThenByDescending(p => p.Id).Take(500).ToListAsync());
            if (!caller.IsHr) list.ForEach(p => { p.DailyWage = 0; p.DeductionAmount = 0; p.CancelReason = null; });
            return ResponseDTO.Succeeded(ErCore.Ok, list);
        }

        public async Task<ResponseDTO> Cancel(CancelPenaltyDto dto, int userId)
        {
            var p = await _core.Db.ErPenalties.FirstOrDefaultAsync(x => x.Id == dto.PenaltyId);
            if (p == null) return ResponseDTO.Error("Penalty not found");
            if (p.Status == PenaltyStatus.Cancelled) return ResponseDTO.Error("Already cancelled");
            var reason = ErCore.Clean(dto.Reason, 1000);
            if (reason == null) return ResponseDTO.Error("Write the reason");
            Cancelled(p, reason, userId);
            await _core.Db.SaveChangesAsync();
            await _core.NotifyAsync(p.UserId, $"أُلغي الجزاء {p.PenaltyNumber}", $"Penalty {p.PenaltyNumber} was cancelled");
            return ResponseDTO.Succeeded("Saved");
        }

        private static void Cancelled(ErPenaltyModel p, string reason, int userId)
        {
            p.Status = PenaltyStatus.Cancelled;
            p.CancelReason = reason;
            // a deduction already sent to payroll is refunded by payroll: keep it "sent" for the record
            if (p.PayrollStatus == PayrollStatus.Pending) p.PayrollStatus = PayrollStatus.NotApplicable;
            p.UpdatedBy = userId;
        }

        public async Task<ResponseDTO> SubmitAppeal(SubmitAppealDto dto, int userId)
        {
            var p = await _core.Db.ErPenalties.FirstOrDefaultAsync(x => x.Id == dto.PenaltyId && x.UserId == userId);
            if (p == null) return ResponseDTO.Error("Penalty not found");
            var (_, appealDays, _, _, _) = await _core.SettingsAsync();
            if (p.Status != PenaltyStatus.Active) return ResponseDTO.Error("This penalty can't be appealed");
            if (DateTime.Now.Date > p.EffectiveDate.Date.AddDays(appealDays)) return ResponseDTO.Error($"The appeal period ({appealDays} days) has passed");
            if (await _core.Db.ErAppeals.AnyAsync(a => a.PenaltyId == p.Id && a.Status != AppealStatus.Withdrawn)) return ResponseDTO.Error("You already appealed this penalty");
            var reason = ErCore.Clean(dto.Reason, 3000);
            if (reason == null) return ResponseDTO.Error("Write the reasons of your appeal");
            _core.Db.ErAppeals.Add(new ErAppealModel { PenaltyId = p.Id, UserId = userId, Reason = reason, CreatedBy = userId });
            p.Status = PenaltyStatus.UnderAppeal;
            await _core.Db.SaveChangesAsync();
            await _core.NotifyHrAsync($"تظلم جديد على الجزاء {p.PenaltyNumber}", $"New appeal on penalty {p.PenaltyNumber}");
            return ResponseDTO.Succeeded("Sent");
        }

        public async Task<ResponseDTO> WithdrawAppeal(int appealId, int userId)
        {
            var a = await _core.Db.ErAppeals.Include(x => x.Penalty).FirstOrDefaultAsync(x => x.Id == appealId && x.UserId == userId);
            if (a == null) return ResponseDTO.Error("Appeal not found");
            if (a.Status != AppealStatus.Submitted) return ResponseDTO.Error("The appeal was already decided");
            a.Status = AppealStatus.Withdrawn;
            if (a.Penalty!.Status == PenaltyStatus.UnderAppeal) a.Penalty.Status = PenaltyStatus.Active;
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Withdrawn");
        }

        public async Task<ResponseDTO> Appeals(AppealStatus? status)
        {
            var q = _core.Db.ErAppeals.AsNoTracking().Include(a => a.Penalty!).ThenInclude(p => p.Violation).AsQueryable();
            if (status.HasValue) q = q.Where(a => a.Status == status);
            var rows = await q.OrderBy(a => a.Status != AppealStatus.Submitted).ThenByDescending(a => a.Id).Take(500).ToListAsync();
            var people = await _core.Perf.PeopleAsync(rows.Select(a => (int?)a.UserId));
            return ResponseDTO.Succeeded(ErCore.Ok, rows.Select(a => ErCore.AppealDto(a, a.Penalty!, people)).ToList());
        }

        public async Task<ResponseDTO> DecideAppeal(DecideAppealDto dto, int userId)
        {
            var a = await _core.Db.ErAppeals.Include(x => x.Penalty).FirstOrDefaultAsync(x => x.Id == dto.AppealId);
            if (a == null) return ResponseDTO.Error("Appeal not found");
            if (a.Status != AppealStatus.Submitted) return ResponseDTO.Error("Already decided");
            if (dto.Decision is not (AppealStatus.Upheld or AppealStatus.Modified or AppealStatus.Accepted)) return ResponseDTO.Error("Invalid decision");
            var note = ErCore.Clean(dto.Note, 3000);
            if (note == null) return ResponseDTO.Error("Write the reasons of the decision");
            var p = a.Penalty!;
            switch (dto.Decision)
            {
                case AppealStatus.Upheld:
                    p.Status = PenaltyStatus.Active;
                    break;
                case AppealStatus.Accepted:
                    var why = "Appeal accepted: " + note;
                    Cancelled(p, why.Length > 1000 ? why[..1000] : why, userId);
                    break;
                case AppealStatus.Modified:
                {
                    if (dto.PenaltyType == null || !Enum.IsDefined(dto.PenaltyType.Value)) return ResponseDTO.Error("Choose the new penalty");
                    var type = dto.PenaltyType.Value;
                    var value = ErSetupService.NeedsValue(type) ? dto.Value ?? 0 : 0;
                    var e = ErCore.CheckValue(type, value);
                    if (e != null) return ResponseDTO.Error(e);
                    // reducing only: the new penalty may not take more wage than the old one
                    if (ErCore.WageDays(type, value) > ErCore.WageDays(p.PenaltyType, p.Value) || Severity(type) > Severity(p.PenaltyType))
                        return ResponseDTO.Error("An appeal can only reduce the penalty");
                    a.OldPenaltyType = p.PenaltyType;
                    a.OldValue = p.Value;
                    p.PenaltyType = type;
                    p.Value = value;
                    p.DeductionAmount = ErCore.Amount(type, value, p.DailyWage);
                    if (p.PayrollStatus != PayrollStatus.Sent) p.PayrollStatus = p.DeductionAmount > 0 ? PayrollStatus.Pending : PayrollStatus.NotApplicable;
                    p.Status = PenaltyStatus.Active;
                    break;
                }
            }
            a.Status = dto.Decision;
            a.DecisionNote = note;
            a.DecidedBy = userId;
            a.DecidedAt = DateTime.UtcNow;
            p.UpdatedBy = userId;
            await _core.Db.SaveChangesAsync();
            var ar = dto.Decision switch { AppealStatus.Upheld => "تأييد الجزاء", AppealStatus.Modified => "تخفيف الجزاء", _ => "إلغاء الجزاء" };
            await _core.NotifyAsync(a.UserId, $"صدر قرار تظلمك على الجزاء {p.PenaltyNumber}: {ar}", $"Your appeal on {p.PenaltyNumber} was decided: {dto.Decision}");
            return ResponseDTO.Succeeded("Saved");
        }

        private static int Severity(PenaltyType t) => t switch
        {
            PenaltyType.Warning => 0,
            PenaltyType.WagePercent or PenaltyType.WageDays or PenaltyType.Suspension => 1,
            PenaltyType.DenyPromotion => 2,
            PenaltyType.DismissalWithAward => 3,
            _ => 4,
        };

        // ------------------------------------------------------------------ payroll

        private async Task<List<ErPenaltyModel>> PayrollRowsAsync(string? period, PayrollStatus? status)
        {
            var q = _core.Db.ErPenalties.AsNoTracking().Include(p => p.Violation)
                .Where(p => p.PayrollStatus == PayrollStatus.Pending || p.PayrollStatus == PayrollStatus.Sent);
            if (!string.IsNullOrWhiteSpace(period)) q = q.Where(p => p.PayrollPeriod == period);
            if (status.HasValue) q = q.Where(p => p.PayrollStatus == status);
            return await q.OrderBy(p => p.PayrollPeriod).ThenBy(p => p.UserId).ToListAsync();
        }

        /// <summary>Ready = the appeal period passed and no appeal is open.</summary>
        private static bool Ready(ErPenaltyDto p, DateTime today) => p.PayrollStatus == PayrollStatus.Pending && p.Status == PenaltyStatus.Active && today > p.AppealDeadline;

        public async Task<ResponseDTO> Payroll(string? period, PayrollStatus? status)
        {
            var list = await DtosAsync(await PayrollRowsAsync(period, status));
            var today = DateTime.Now.Date;
            return ResponseDTO.Succeeded(ErCore.Ok, list.Select(p => new { penalty = p, ready = Ready(p, today) }).ToList());
        }

        public async Task<byte[]> PayrollExcel(string? period)
        {
            var list = await DtosAsync(await PayrollRowsAsync(period, PayrollStatus.Pending));
            var today = DateTime.Now.Date;
            var codes = await _core.Db.SalaryCodes.AsNoTracking().Where(s => s.IsBasic).Select(s => s.Code).FirstOrDefaultAsync();
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Deductions");
            ws.RightToLeft = true;
            var headers = new[] { "EmployeeCode", "EmployeeName", "Period", "PenaltyNumber", "Violation", "Penalty", "DailyWage", "Amount", "BasicSalaryCode", "Ready" };
            for (var i = 0; i < headers.Length; i++) ws.Cell(1, i + 1).Value = headers[i];
            ws.Range(1, 1, 1, headers.Length).Style.Font.Bold = true;
            ws.Range(1, 1, 1, headers.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#E8F3F1");
            var r = 2;
            foreach (var p in list)
            {
                ws.Cell(r, 1).Value = p.Employee.Code ?? "";
                ws.Cell(r, 2).Value = p.Employee.Name;
                ws.Cell(r, 3).Value = p.PayrollPeriod ?? "";
                ws.Cell(r, 4).Value = p.PenaltyNumber;
                ws.Cell(r, 5).Value = p.ViolationName ?? "";
                ws.Cell(r, 6).Value = ErDefaults.PenaltyText(p.PenaltyType, p.Value);
                ws.Cell(r, 7).Value = p.DailyWage;
                ws.Cell(r, 8).Value = p.DeductionAmount;
                ws.Cell(r, 9).Value = codes ?? "";
                ws.Cell(r, 10).Value = Ready(p, today) ? "Yes" : "No (appeal period)";
                r++;
            }
            ws.Columns().AdjustToContents();
            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        public async Task<ResponseDTO> MarkSent(MarkPayrollDto dto, int userId)
        {
            var rows = await _core.Db.ErPenalties.Where(p => dto.PenaltyIds.Contains(p.Id) && p.PayrollStatus == PayrollStatus.Pending && p.Status == PenaltyStatus.Active).ToListAsync();
            var (_, appealDays, _, _, _) = await _core.SettingsAsync();
            var today = DateTime.Now.Date;
            var ready = rows.Where(p => today > p.EffectiveDate.Date.AddDays(appealDays)).ToList();
            foreach (var p in ready)
            {
                p.PayrollStatus = PayrollStatus.Sent;
                p.PayrollSentAt = DateTime.UtcNow;
                p.UpdatedBy = userId;
            }
            await _core.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", new { sent = ready.Count, skipped = dto.PenaltyIds.Count - ready.Count });
        }
    }
}
