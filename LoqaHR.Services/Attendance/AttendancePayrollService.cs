using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Attendance;
using LoqaHR.Dtos.Attendance;
using LoqaHR.ERPIntegration.Interfaces;
using LoqaHR.ERPIntegration.Model;
using LoqaHR.Services.Employee;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Attendance
{
    /// <summary>
    /// Attendance deductions / additions to payroll (HR):
    ///   setup   – pay codes (D365 transaction types and the salary items they are calculated on) and rules;
    ///   monthly – generate from the approved timesheets, review / adjust, approve, send to D365.
    /// The calculation itself is in <see cref="AttendancePayrollEngine"/>.
    /// </summary>
    public interface IAttendancePayrollService
    {
        Task<ResponseDTO> GetPayCodes();
        Task<ResponseDTO> SavePayCode(SaveAttendancePayCode dto, int userId);
        Task<ResponseDTO> DeletePayCode(int id);

        Task<ResponseDTO> GetRules();
        Task<ResponseDTO> SaveRule(SaveAttendancePayRule dto, int userId);
        Task<ResponseDTO> DeleteRule(int id);

        Task<ResponseDTO> GetRuns(int? year);
        Task<ResponseDTO> GetRun(int id);
        Task<ResponseDTO> GetLineEvents(int lineId);
        Task<ResponseDTO> Generate(GenerateAttendancePayroll dto, int userId);
        Task<ResponseDTO> UpdateLine(UpdateAttendancePayrollLine dto, int userId);
        Task<ResponseDTO> Approve(int id, int userId);
        Task<ResponseDTO> Reopen(int id, int userId);
        Task<ResponseDTO> DeleteRun(int id);
        Task<ResponseDTO> Send(SendAttendancePayroll dto, int userId);
    }

    public class AttendancePayrollService : IAttendancePayrollService
    {
        private const string Ok = "Done";
        private const int MaxNamesInResult = 200;

        private readonly AppDbContext _db;
        private readonly WorkCalendar _calendar;
        private readonly IEmployeeSalary _salary;
        private readonly IERPSrvs _erp;

        public AttendancePayrollService(AppDbContext db, WorkCalendar calendar, IEmployeeSalary salary, IERPSrvs erp)
        {
            _db = db;
            _calendar = calendar;
            _salary = salary;
            _erp = erp;
        }

        // ================================================================== pay codes

        public async Task<ResponseDTO> GetPayCodes()
        {
            var codes = await _db.AttendancePayCodes.AsNoTracking()
                .Include(c => c.Lines).ThenInclude(l => l.SalaryCode)
                .OrderBy(c => c.Code)
                .ToListAsync();
            var used = await _db.AttendancePayRules.AsNoTracking()
                .GroupBy(r => r.PayCodeId).Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            var list = codes.Select(c => new AttendancePayCodeDto
            {
                Id = c.Id, Code = c.Code, Name = c.Name, Type = c.Type, Rate = c.Rate, MonthDays = c.MonthDays,
                MaxDaysPerMonth = c.MaxDaysPerMonth, IsActive = c.IsActive,
                UsedInRules = used.TryGetValue(c.Id, out var n) ? n : 0,
                Lines = c.Lines.OrderBy(l => l.SalaryCode?.SortOrder).Select(l => new PayCodeLineDto
                {
                    SalaryCodeId = l.SalaryCodeId, SalaryCode = l.SalaryCode?.Code, SalaryCodeName = l.SalaryCode?.Name, Percent = l.Percent,
                }).ToList(),
            }).ToList();
            return ResponseDTO.Succeeded(Ok, list);
        }

        public async Task<ResponseDTO> SavePayCode(SaveAttendancePayCode dto, int userId)
        {
            if (dto == null) return ResponseDTO.Error("No data");
            var code = (dto.Code ?? "").Trim().ToUpperInvariant();
            var name = (dto.Name ?? "").Trim();
            var errors = new List<string>();
            if (code.Length == 0) errors.Add("Enter the code (the D365 transaction type)");
            else if (code.Length > 20) errors.Add("The code can't be longer than 20 characters");
            if (name.Length == 0) errors.Add("Enter the name");
            else if (name.Length > 100) errors.Add("The name can't be longer than 100 characters");
            if (!Enum.IsDefined(dto.Type)) errors.Add("Choose deduction or earning");
            if (dto.Rate <= 0 || dto.Rate > 10) errors.Add("The rate is between 0 and 10");
            if (dto.MonthDays is < 1 or > 31) errors.Add("Days of the month are 1 to 31");
            if (dto.MaxDaysPerMonth is <= 0 or > 31) errors.Add("The monthly limit is 1 to 31 days, or empty for none");

            var lines = dto.Lines ?? new();
            if (lines.Count == 0) errors.Add("Add at least one salary item");
            if (lines.Any(l => l.Percent <= 0 || l.Percent > 100)) errors.Add("Each salary item's percentage is between 0 and 100");
            if (lines.GroupBy(l => l.SalaryCodeId).Any(g => g.Count() > 1)) errors.Add("A salary item is listed twice");
            var salaryIds = lines.Select(l => l.SalaryCodeId).Distinct().ToList();
            var found = await _db.SalaryCodes.CountAsync(s => salaryIds.Contains(s.Id));
            if (found != salaryIds.Count) errors.Add("A salary item was not found");

            if (code.Length > 0 && await _db.AttendancePayCodes.AnyAsync(c => c.Code == code && c.Id != (dto.Id ?? 0)))
                errors.Add($"The code {code} already exists");
            if (errors.Count > 0) return ResponseDTO.ErrorData(errors[0], errors);

            AttendancePayCodeModel? row;
            if (dto.Id is > 0)
            {
                row = await _db.AttendancePayCodes.Include(c => c.Lines).FirstOrDefaultAsync(c => c.Id == dto.Id);
                if (row == null) return ResponseDTO.Error("Pay code not found");
                _db.AttendancePayCodeLines.RemoveRange(row.Lines);
                row.Lines.Clear();
                row.UpdatedBy = userId;
            }
            else
            {
                row = new AttendancePayCodeModel { CreatedBy = userId };
                _db.AttendancePayCodes.Add(row);
            }

            row.Code = code;
            row.Name = name;
            row.Type = dto.Type;
            row.Rate = dto.Rate;
            row.MonthDays = dto.MonthDays;
            row.MaxDaysPerMonth = dto.MaxDaysPerMonth;
            row.IsActive = dto.IsActive;
            foreach (var l in lines)
                row.Lines.Add(new AttendancePayCodeLineModel { SalaryCodeId = l.SalaryCodeId, Percent = l.Percent, CreatedBy = userId });

            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", row.Id);
        }

        public async Task<ResponseDTO> DeletePayCode(int id)
        {
            var row = await _db.AttendancePayCodes.FirstOrDefaultAsync(c => c.Id == id);
            if (row == null) return ResponseDTO.Error("Pay code not found");
            if (await _db.AttendancePayRules.AnyAsync(r => r.PayCodeId == id))
                return ResponseDTO.Error("Rules use this pay code: change them first, or make the code inactive");
            if (await _db.AttendancePayrollLines.AnyAsync(l => l.PayCodeId == id))
                return ResponseDTO.Error("Monthly payrolls use this pay code: make it inactive instead");
            _db.AttendancePayCodes.Remove(row);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================== rules

        public async Task<ResponseDTO> GetRules()
        {
            var rules = await _db.AttendancePayRules.AsNoTracking()
                .Include(r => r.Steps).Include(r => r.PayCode)
                .OrderBy(r => r.EventType).ThenBy(r => r.FromMinutes).ThenBy(r => r.Name)
                .ToListAsync();
            var list = rules.Select(r => new AttendancePayRuleDto
            {
                Id = r.Id, Name = r.Name, EventType = r.EventType, FromMinutes = r.FromMinutes, ToMinutes = r.ToMinutes,
                PayCodeId = r.PayCodeId, PayCode = r.PayCode?.Code, PayCodeName = r.PayCode?.Name,
                PayType = r.PayCode?.Type ?? AttendancePayType.Deduction, IsActive = r.IsActive,
                Steps = r.Steps.OrderBy(s => s.Occurrence).Select(s => new PayRuleStepDto { Occurrence = s.Occurrence, Action = s.Action, Value = s.Value }).ToList(),
            }).ToList();
            return ResponseDTO.Succeeded(Ok, list);
        }

        public async Task<ResponseDTO> SaveRule(SaveAttendancePayRule dto, int userId)
        {
            if (dto == null) return ResponseDTO.Error("No data");
            var name = (dto.Name ?? "").Trim();
            var errors = new List<string>();
            if (name.Length == 0) errors.Add("Enter the rule name");
            else if (name.Length > 100) errors.Add("The name can't be longer than 100 characters");
            if (!Enum.IsDefined(dto.EventType)) errors.Add("Choose the attendance event");

            var usesMinutes = AttendancePayrollEngine.UsesMinutes(dto.EventType);
            var from = usesMinutes ? dto.FromMinutes : 0;
            int? to = usesMinutes ? dto.ToMinutes : null;
            if (from < 0 || from > 1440) errors.Add("'From' minutes are 0 to 1440");
            if (to != null && (to < from || to > 1440)) errors.Add("'To' minutes must be at least 'From' and at most 1440");

            var payCode = await _db.AttendancePayCodes.AsNoTracking().FirstOrDefaultAsync(c => c.Id == dto.PayCodeId);
            if (payCode == null) errors.Add("Choose the pay code");
            else if (!payCode.IsActive && dto.IsActive) errors.Add($"The pay code {payCode.Code} is inactive");

            var steps = (dto.Steps ?? new()).OrderBy(s => s.Occurrence).ToList();
            if (steps.Count == 0) errors.Add("Add the penalty of the first occurrence at least");
            if (steps.Any(s => s.Occurrence is < 1 or > 31)) errors.Add("Occurrences are 1 to 31");
            if (steps.GroupBy(s => s.Occurrence).Any(g => g.Count() > 1)) errors.Add("An occurrence is listed twice");
            foreach (var s in steps)
            {
                var problem = CheckStep(s);
                if (problem != null) errors.Add($"Occurrence {s.Occurrence}: {problem}");
            }
            if (errors.Count > 0) return ResponseDTO.ErrorData(errors[0], errors);

            AttendancePayRuleModel? row;
            if (dto.Id is > 0)
            {
                row = await _db.AttendancePayRules.Include(r => r.Steps).FirstOrDefaultAsync(r => r.Id == dto.Id);
                if (row == null) return ResponseDTO.Error("Rule not found");
                _db.AttendancePayRuleSteps.RemoveRange(row.Steps);
                row.Steps.Clear();
                row.UpdatedBy = userId;
            }
            else
            {
                row = new AttendancePayRuleModel { CreatedBy = userId };
                _db.AttendancePayRules.Add(row);
            }

            row.Name = name;
            row.EventType = dto.EventType;
            row.FromMinutes = from;
            row.ToMinutes = to;
            row.PayCodeId = dto.PayCodeId;
            row.IsActive = dto.IsActive;
            foreach (var s in steps)
                row.Steps.Add(new AttendancePayRuleStepModel
                {
                    Occurrence = s.Occurrence,
                    Action = s.Action,
                    Value = s.Action == AttendanceRuleAction.None ? 0 : s.Value,
                    CreatedBy = userId,
                });

            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", row.Id);
        }

        private static string? CheckStep(SavePayRuleStep s) => s.Action switch
        {
            AttendanceRuleAction.None => null,
            AttendanceRuleAction.DayPercent when s.Value is <= 0 or > 100 => "the percentage of a day is 1 to 100",
            AttendanceRuleAction.Days when s.Value is <= 0 or > 30 => "days are more than 0 and at most 30",
            AttendanceRuleAction.ActualMinutes when s.Value is <= 0 or > 10 => "the minutes factor is more than 0 and at most 10",
            _ when !Enum.IsDefined(s.Action) => "choose the penalty",
            _ => null,
        };

        public async Task<ResponseDTO> DeleteRule(int id)
        {
            var row = await _db.AttendancePayRules.FirstOrDefaultAsync(r => r.Id == id);
            if (row == null) return ResponseDTO.Error("Rule not found");
            _db.AttendancePayRules.Remove(row);   // monthly payrolls keep the rule's name on their events
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================== monthly runs: read

        public async Task<ResponseDTO> GetRuns(int? year)
        {
            var q = _db.AttendancePayrollRuns.AsNoTracking();
            if (year is > 0) q = q.Where(r => r.Year == year);
            var runs = await q.OrderByDescending(r => r.Year).ThenByDescending(r => r.Month).ToListAsync();
            var ids = runs.Select(r => r.Id).ToList();
            var totals = await _db.AttendancePayrollLines.AsNoTracking()
                .Where(l => ids.Contains(l.RunId))
                .Select(l => new { l.RunId, l.UserId, l.Type, l.Amount, l.IsExcluded, l.ErpStatus })
                .ToListAsync();
            var names = await NamesAsync(runs.SelectMany(r => new[] { r.GeneratedBy, r.ApprovedBy }));

            var list = runs.Select(r =>
            {
                var dto = new AttendancePayrollRunDto();
                FillRun(dto, r, names);
                var lines = totals.Where(t => t.RunId == r.Id).ToList();
                dto.Employees = lines.Select(l => l.UserId).Distinct().Count();
                dto.LinesCount = lines.Count;
                dto.TotalDeductions = lines.Where(l => !l.IsExcluded && l.Type == AttendancePayType.Deduction).Sum(l => l.Amount);
                dto.TotalEarnings = lines.Where(l => !l.IsExcluded && l.Type == AttendancePayType.Earning).Sum(l => l.Amount);
                dto.SentLines = lines.Count(l => l.ErpStatus == AttendancePayrollErpStatus.Sent);
                dto.FailedLines = lines.Count(l => l.ErpStatus == AttendancePayrollErpStatus.Failed);
                return dto;
            }).ToList();
            return ResponseDTO.Succeeded(Ok, list);
        }

        public async Task<ResponseDTO> GetRun(int id)
        {
            var run = await _db.AttendancePayrollRuns.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (run == null) return ResponseDTO.Error("Monthly payroll not found");

            var lines = await _db.AttendancePayrollLines.AsNoTracking()
                .Where(l => l.RunId == id)
                .Select(l => new AttendancePayrollLineDto
                {
                    Id = l.Id, UserId = l.UserId, WorkerCode = l.WorkerCode,
                    WorkerName = l.User == null ? null : (l.User.FirstName + " " + l.User.LastName).Trim(),
                    DepartmentCode = l.User == null ? null : l.User.DepartmentCode,
                    PayCodeId = l.PayCodeId, PayCode = l.PayCode!.Code, PayCodeName = l.PayCode.Name, Type = l.Type,
                    Occurrences = l.Occurrences, Days = l.Days, Minutes = l.Minutes, DayValue = l.DayValue,
                    CalculatedAmount = l.CalculatedAmount, Amount = l.Amount, IsAdjusted = l.IsAdjusted, IsExcluded = l.IsExcluded,
                    Notes = l.Notes, ErpStatus = l.ErpStatus, ErpTransactionCodeId = l.ErpTransactionCodeId, ErpMessage = l.ErpMessage,
                })
                .ToListAsync();

            var names = await NamesAsync(new[] { run.GeneratedBy, run.ApprovedBy });
            var dto = new AttendancePayrollRunDetailsDto { Lines = lines.OrderBy(l => l.WorkerName).ThenBy(l => l.PayCode).ToList() };
            FillRun(dto, run, names);
            dto.Employees = lines.Select(l => l.UserId).Distinct().Count();
            dto.LinesCount = lines.Count;
            dto.TotalDeductions = lines.Where(l => !l.IsExcluded && l.Type == AttendancePayType.Deduction).Sum(l => l.Amount);
            dto.TotalEarnings = lines.Where(l => !l.IsExcluded && l.Type == AttendancePayType.Earning).Sum(l => l.Amount);
            dto.SentLines = lines.Count(l => l.ErpStatus == AttendancePayrollErpStatus.Sent);
            dto.FailedLines = lines.Count(l => l.ErpStatus == AttendancePayrollErpStatus.Failed);
            return ResponseDTO.Succeeded(Ok, dto);
        }

        public async Task<ResponseDTO> GetLineEvents(int lineId)
        {
            if (!await _db.AttendancePayrollLines.AnyAsync(l => l.Id == lineId)) return ResponseDTO.Error("Line not found");
            var events = await _db.AttendancePayrollEvents.AsNoTracking()
                .Where(e => e.LineId == lineId)
                .OrderBy(e => e.Date).ThenBy(e => e.EventType)
                .Select(e => new AttendancePayrollEventDto
                {
                    Date = e.Date, EventType = e.EventType, RuleName = e.RuleName, EventMinutes = e.EventMinutes,
                    ScheduledMinutes = e.ScheduledMinutes, Occurrence = e.Occurrence, Action = e.Action, Value = e.Value,
                    Days = e.Days, Minutes = e.Minutes, Amount = e.Amount,
                })
                .ToListAsync();
            return ResponseDTO.Succeeded(Ok, events);
        }

        // ================================================================== generate

        /// <summary>
        /// Builds (or rebuilds, while Draft) the month's lines from the approved timesheets. A rebuild keeps the amount,
        /// exclusion and notes HR set on a line of the same employee and pay code.
        /// </summary>
        public async Task<ResponseDTO> Generate(GenerateAttendancePayroll dto, int userId)
        {
            if (dto == null || dto.Year is < 2000 or > 2100 || dto.Month is < 1 or > 12) return ResponseDTO.Error("Month is not valid");
            var from = new DateTime(dto.Year, dto.Month, 1);
            var to = from.AddMonths(1).AddDays(-1);
            if (to >= DateTime.Now.Date) return ResponseDTO.Error("A month can be generated after it ends");
            if ((dto.Notes ?? "").Length > 500) return ResponseDTO.Error("Notes can't be longer than 500 characters");

            var run = await _db.AttendancePayrollRuns.Include(r => r.Lines)
                .FirstOrDefaultAsync(r => r.Year == dto.Year && r.Month == dto.Month);
            if (run != null && run.Status != AttendancePayrollRunStatus.Draft)
                return ResponseDTO.Error("This month's payroll is already approved or sent. Reopen it first (possible until it is sent).");

            // setup
            var payCodes = await _db.AttendancePayCodes.AsNoTracking().Include(c => c.Lines)
                .Where(c => c.IsActive).ToListAsync();
            var codeDefs = payCodes.ToDictionary(c => c.Id, c => new AttendancePayrollEngine.PayCode(
                c.Id, c.Code, c.Type, c.Rate, c.MonthDays, c.MaxDaysPerMonth,
                c.Lines.ToDictionary(l => l.SalaryCodeId, l => l.Percent)));
            var rules = (await _db.AttendancePayRules.AsNoTracking().Include(r => r.Steps)
                    .Where(r => r.IsActive).ToListAsync())
                .Where(r => codeDefs.ContainsKey(r.PayCodeId))
                .Select(r => new AttendancePayrollEngine.Rule(r.Id, r.Name, r.EventType, r.FromMinutes, r.ToMinutes, r.PayCodeId,
                    r.Steps.Select(s => new AttendancePayrollEngine.Step(s.Occurrence, s.Action, s.Value)).ToList()))
                .ToList();
            if (rules.Count == 0) return ResponseDTO.Error("There are no active rules with an active pay code");

            // employees: approved timesheets only
            var approvedIds = await _db.TimesheetPeriods.AsNoTracking()
                .Where(p => p.Year == dto.Year && p.Month == dto.Month && p.Status == RequestStatus.Approved)
                .Select(p => p.UserId).Distinct().ToListAsync();
            var result = new AttendancePayrollGenerateResult
            {
                NotApproved = await _db.Users.AsNoTracking()
                    .Where(u => u.Status == UserStatus.Active && !approvedIds.Contains(u.Id))
                    .OrderBy(u => u.FirstName).ThenBy(u => u.LastName)
                    .Select(u => (u.FirstName + " " + u.LastName).Trim())
                    .Take(MaxNamesInResult).ToListAsync(),
            };

            var calendar = await _calendar.BuildAsync(approvedIds, from, to);
            var newLines = new List<AttendancePayrollLineModel>();
            foreach (var id in approvedIds)
            {
                if (!calendar.People.TryGetValue(id, out var person) || !calendar.Days.TryGetValue(id, out var days)) continue;
                var events = AttendancePayrollEngine.EventsOf(days);
                if (!events.Any(e => AttendancePayrollEngine.Match(rules, e) != null)) continue;

                if (string.IsNullOrWhiteSpace(person.Code))
                {
                    result.NoCode.Add(person.Name);
                    continue;
                }
                var salary = await _salary.GetAsync(id, to);
                if (salary == null)
                {
                    result.NoSalary.Add(person.Name);
                    continue;
                }

                var items = salary.Lines.Select(l => new AttendancePayrollEngine.SalaryItem(l.SalaryCodeId, l.Amount)).ToList();
                foreach (var line in AttendancePayrollEngine.Calculate(events, rules, codeDefs, items))
                {
                    var summary = AttendancePayrollEngine.Summary(line.Charges.GroupBy(c => c.EventType).Select(g => (g.Key, g.Count())));
                    newLines.Add(new AttendancePayrollLineModel
                    {
                        UserId = id,
                        WorkerCode = person.Code,
                        PayCodeId = line.PayCodeId,
                        Type = line.Type,
                        Occurrences = line.Charges.Count,
                        Days = line.Days,
                        Minutes = line.Minutes,
                        DayValue = line.DayValue,
                        CalculatedAmount = line.Amount,
                        Amount = line.Amount,
                        Notes = line.Capped ? $"{summary} (monthly limit)" : summary,
                        CreatedBy = userId,
                        Events = line.Charges.Select(c => new AttendancePayrollEventModel
                        {
                            Date = c.Date, EventType = c.EventType, RuleId = c.RuleId, RuleName = c.RuleName,
                            EventMinutes = c.EventMinutes, ScheduledMinutes = c.ScheduledMinutes, Occurrence = c.Occurrence,
                            Action = c.Action, Value = c.Value, Days = c.Days, Minutes = c.Minutes, Amount = c.Amount,
                            CreatedBy = userId,
                        }).ToList(),
                    });
                }
            }

            if (run == null)
            {
                run = new AttendancePayrollRunModel
                {
                    RunNumber = $"ATT-{dto.Year:0000}{dto.Month:00}",
                    Year = dto.Year,
                    Month = dto.Month,
                    CreatedBy = userId,
                };
                _db.AttendancePayrollRuns.Add(run);
            }
            else
            {
                // keep HR's changes on the same employee + pay code
                var previous = run.Lines.ToDictionary(l => (l.UserId, l.PayCodeId));
                foreach (var line in newLines)
                {
                    if (!previous.TryGetValue((line.UserId, line.PayCodeId), out var old) || !(old.IsAdjusted || old.IsExcluded)) continue;
                    line.IsExcluded = old.IsExcluded;
                    if (old.IsAdjusted)
                    {
                        line.Amount = old.Amount;
                        line.IsAdjusted = old.Amount != line.CalculatedAmount;
                    }
                    if (!string.IsNullOrWhiteSpace(old.Notes)) line.Notes = old.Notes;
                    result.KeptAdjustments++;
                }
                _db.AttendancePayrollLines.RemoveRange(run.Lines);   // their events go with them (cascade)
                run.Lines.Clear();
                run.UpdatedBy = userId;
            }

            run.Status = AttendancePayrollRunStatus.Draft;
            run.Notes = dto.Notes?.Trim();
            run.GeneratedAt = DateTime.UtcNow;
            run.GeneratedBy = userId;
            run.ApprovedAt = null;
            run.ApprovedBy = null;
            foreach (var line in newLines) run.Lines.Add(line);

            await _db.SaveChangesAsync();

            result.RunId = run.Id;
            result.Lines = newLines.Count;
            result.Employees = newLines.Select(l => l.UserId).Distinct().Count();
            return ResponseDTO.Succeeded("Generated", result);
        }

        // ================================================================== review, approve

        public async Task<ResponseDTO> UpdateLine(UpdateAttendancePayrollLine dto, int userId)
        {
            if (dto == null) return ResponseDTO.Error("No data");
            var line = await _db.AttendancePayrollLines.Include(l => l.Run).FirstOrDefaultAsync(l => l.Id == dto.Id);
            if (line == null) return ResponseDTO.Error("Line not found");
            if (line.Run!.Status != AttendancePayrollRunStatus.Draft) return ResponseDTO.Error("Lines can be changed while the payroll is a draft");
            if (dto.Amount < 0) return ResponseDTO.Error("The amount can't be negative");
            if ((dto.Notes ?? "").Length > 500) return ResponseDTO.Error("Notes can't be longer than 500 characters");

            line.Amount = decimal.Round(dto.Amount, 2);
            line.IsAdjusted = line.Amount != line.CalculatedAmount;
            line.IsExcluded = dto.IsExcluded;
            line.Notes = string.IsNullOrWhiteSpace(dto.Notes) ? null : dto.Notes.Trim();
            line.UpdatedBy = userId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }

        public async Task<ResponseDTO> Approve(int id, int userId)
        {
            var run = await _db.AttendancePayrollRuns.FirstOrDefaultAsync(r => r.Id == id);
            if (run == null) return ResponseDTO.Error("Monthly payroll not found");
            if (run.Status != AttendancePayrollRunStatus.Draft) return ResponseDTO.Error("Only a draft can be approved");
            if (!await _db.AttendancePayrollLines.AnyAsync(l => l.RunId == id && !l.IsExcluded && l.Amount > 0))
                return ResponseDTO.Error("There is nothing to send: every line is excluded or zero");

            run.Status = AttendancePayrollRunStatus.Approved;
            run.ApprovedAt = DateTime.UtcNow;
            run.ApprovedBy = userId;
            run.UpdatedBy = userId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Approved");
        }

        /// <summary>Back to draft. Not once anything was sent: D365 already has those documents.</summary>
        public async Task<ResponseDTO> Reopen(int id, int userId)
        {
            var run = await _db.AttendancePayrollRuns.FirstOrDefaultAsync(r => r.Id == id);
            if (run == null) return ResponseDTO.Error("Monthly payroll not found");
            if (run.Status != AttendancePayrollRunStatus.Approved) return ResponseDTO.Error("Only an approved payroll that was not sent can be reopened");

            run.Status = AttendancePayrollRunStatus.Draft;
            run.ApprovedAt = null;
            run.ApprovedBy = null;
            run.UpdatedBy = userId;
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Reopened");
        }

        public async Task<ResponseDTO> DeleteRun(int id)
        {
            var run = await _db.AttendancePayrollRuns.FirstOrDefaultAsync(r => r.Id == id);
            if (run == null) return ResponseDTO.Error("Monthly payroll not found");
            if (run.Status != AttendancePayrollRunStatus.Draft) return ResponseDTO.Error("Only a draft can be deleted");
            _db.AttendancePayrollRuns.Remove(run);
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        // ================================================================== send to D365

        /// <summary>
        /// One D365 document per pay code, with the lines that are not excluded, not zero and not sent yet.
        /// The document's ExternalReference ("ATT-yyyyMM-CODE") makes a repeated send return the existing document.
        /// D365 saves a document whole or not at all, so the lines of a refused pay code stay to send again.
        /// </summary>
        public async Task<ResponseDTO> Send(SendAttendancePayroll dto, int userId)
        {
            if (dto == null) return ResponseDTO.Error("No data");
            var run = await _db.AttendancePayrollRuns
                .Include(r => r.Lines).ThenInclude(l => l.PayCode)
                .FirstOrDefaultAsync(r => r.Id == dto.Id);
            if (run == null) return ResponseDTO.Error("Monthly payroll not found");
            if (run.Status is not (AttendancePayrollRunStatus.Approved or AttendancePayrollRunStatus.PartiallySent))
                return ResponseDTO.Error("Approve the payroll before sending it");

            foreach (var l in run.Lines.Where(l => l.ErpStatus != AttendancePayrollErpStatus.Sent && (l.IsExcluded || l.Amount <= 0)))
                l.ErpStatus = AttendancePayrollErpStatus.Skipped;

            var toSend = run.Lines.Where(l => !l.IsExcluded && l.Amount > 0 && l.ErpStatus != AttendancePayrollErpStatus.Sent).ToList();
            var monthEnd = new DateTime(run.Year, run.Month, 1).AddMonths(1).AddDays(-1);
            var documents = new List<object>();

            foreach (var group in toSend.GroupBy(l => l.PayCode!.Code))
            {
                var request = new ERPPayrollTransactionRequest
                {
                    ExternalReference = $"{run.RunNumber}-{group.Key}",
                    TransactionType = group.Key,
                    TransDate = monthEnd,
                    Month = run.Month,
                    Year = run.Year,
                    Notes = $"Attendance {run.RunNumber}",
                    Activate = dto.Activate,
                    Lines = group.Select(l => new ERPPayrollTransactionLine
                    {
                        WorkerCode = l.WorkerCode ?? "",
                        Amount = l.Amount,
                        Notes = Cut(l.Notes, 1260),
                        Memo = run.RunNumber,
                    }).ToList(),
                };

                var result = await _erp.CreatePayrollTransaction(request);
                var message = result.Describe();
                foreach (var l in group)
                {
                    if (result.IsSuccess)
                    {
                        l.ErpStatus = AttendancePayrollErpStatus.Sent;
                        l.ErpTransactionCodeId = result.TransactionCodeId;
                        l.ErpMessage = null;
                    }
                    else
                    {
                        // D365 prefixes line errors with "Line n (worker code)"
                        var own = result.Errors.Where(e => !string.IsNullOrEmpty(l.WorkerCode) && e.Contains($"({l.WorkerCode})")).ToList();
                        l.ErpStatus = AttendancePayrollErpStatus.Failed;
                        l.ErpMessage = Cut(own.Count > 0 ? string.Join(" | ", own) : message, 1000);
                    }
                    l.UpdatedBy = userId;
                }
                documents.Add(new { payCode = group.Key, success = result.IsSuccess, duplicate = result.IsDuplicate, transactionCodeId = result.TransactionCodeId, message });
            }

            var failed = run.Lines.Any(l => l.ErpStatus == AttendancePayrollErpStatus.Failed);
            run.Status = failed ? AttendancePayrollRunStatus.PartiallySent : AttendancePayrollRunStatus.Sent;
            run.SentAt = DateTime.UtcNow;
            run.SentBy = userId;
            run.UpdatedBy = userId;
            await _db.SaveChangesAsync();

            var data = new { status = run.Status, documents };
            return failed
                ? ResponseDTO.ErrorData("Some pay codes were refused by payroll; see the lines", data)
                : ResponseDTO.Succeeded("Sent", data);
        }

        // ================================================================== helpers

        private static string? Cut(string? s, int max) => s == null ? null : s.Length <= max ? s : s[..max];

        private async Task<Dictionary<int, string>> NamesAsync(IEnumerable<int?> ids)
        {
            var list = ids.Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToList();
            if (list.Count == 0) return new();
            return await _db.Users.AsNoTracking().Where(u => list.Contains(u.Id))
                .Select(u => new { u.Id, Name = (u.FirstName + " " + u.LastName).Trim() })
                .ToDictionaryAsync(u => u.Id, u => u.Name);
        }

        private static void FillRun(AttendancePayrollRunDto dto, AttendancePayrollRunModel r, Dictionary<int, string> names)
        {
            dto.Id = r.Id;
            dto.RunNumber = r.RunNumber;
            dto.Year = r.Year;
            dto.Month = r.Month;
            dto.Status = r.Status;
            dto.Notes = r.Notes;
            dto.GeneratedAt = r.GeneratedAt;
            dto.GeneratedByName = r.GeneratedBy.HasValue && names.TryGetValue(r.GeneratedBy.Value, out var g) ? g : null;
            dto.ApprovedAt = r.ApprovedAt;
            dto.ApprovedByName = r.ApprovedBy.HasValue && names.TryGetValue(r.ApprovedBy.Value, out var a) ? a : null;
            dto.SentAt = r.SentAt;
        }
    }
}
