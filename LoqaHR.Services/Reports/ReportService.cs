using ClosedXML.Excel;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Learning;
using LoqaHR.Access.Models.Talent;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.Reports;
using LoqaHR.Services.Performance;
using LoqaHR.Services.Talent;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Reports
{
    public interface IReportService
    {
        Task<ResponseDTO> Headcount(string? date);
        Task<ResponseDTO> Turnover(string? from, string? to, string? department);
        Task<ResponseDTO> Nitaqat(string? date);
        Task<ResponseDTO> Payroll(string? department);
        Task<ResponseDTO> LearningTalent(int? year);

        Task<ResponseDTO> Workforce(string? search, bool missingOnly);
        Task<ResponseDTO> SaveWorkforce(SaveWorkforceDto dto, int byUserId);
        Task<byte[]> WorkforceTemplateAsync();
        Task<ResponseDTO> ImportWorkforce(Stream file, int byUserId);
    }

    /// <summary>
    /// The standard HR reports: headcount, turnover, Saudization (Nitaqat), payroll structure and
    /// learning / talent indicators; plus the workforce data the Nitaqat report needs (nationality and
    /// disability per employee). All figures come from <see cref="WorkforceData"/>.
    /// </summary>
    public class ReportService : IReportService
    {
        private readonly WorkforceData _w;

        public ReportService(WorkforceData w) => _w = w;

        private static decimal Pct(decimal part, decimal whole) => whole <= 0 ? 0 : Math.Round(part * 100 / whole, 1);

        private static List<CountRow> Counts(IEnumerable<string?> keys, string emptyKey = "-")
        {
            var list = keys.Select(k => string.IsNullOrWhiteSpace(k) ? emptyKey : k!).ToList();
            return list.GroupBy(k => k).Select(g => new CountRow { Key = g.Key, Count = g.Count(), Percent = Pct(g.Count(), list.Count) })
                .OrderByDescending(r => r.Count).ThenBy(r => r.Key).ToList();
        }

        private static DateTime MonthEnd(DateTime d) => new DateTime(d.Year, d.Month, 1).AddMonths(1).AddDays(-1);

        private static string AgeBand(int? age) => age switch
        {
            null => "-",
            < 25 => "<25",
            < 35 => "25-34",
            < 45 => "35-44",
            < 55 => "45-54",
            _ => "55+",
        };

        private static string ServiceBand(double years) => years switch
        {
            < 1 => "<1",
            < 3 => "1-3",
            < 5 => "3-5",
            < 10 => "5-10",
            _ => "10+",
        };

        // ================================================================== headcount

        public async Task<ResponseDTO> Headcount(string? date)
        {
            var day = (PerformanceCore.Date(date) ?? DateTime.Today).Date;
            var facts = await _w.FactsAsync();
            var active = facts.Where(f => f.ActiveOn(day)).ToList();
            var yearAgo = day.AddMonths(-12);
            var ages = active.Select(f => f.Age(day)).Where(a => a.HasValue).Select(a => (decimal)a!.Value).ToList();
            var dto = new HeadcountDto
            {
                Date = day,
                Total = active.Count,
                Saudi = active.Count(f => f.IsSaudi),
                NonSaudi = active.Count(f => !f.IsSaudi && f.Nationality != null),
                Male = active.Count(f => f.Gender == UserGender.Male),
                Female = active.Count(f => f.Gender == UserGender.Female),
                AverageAge = ages.Count == 0 ? 0 : Math.Round(ages.Average(), 1),
                AverageService = active.Count == 0 ? 0 : Math.Round((decimal)active.Average(f => f.YearsOfService(day)), 1),
                HiresLast12 = facts.Count(f => f.Start > yearAgo && f.Start <= day),
                ExitsLast12 = facts.Count(f => f.ExitDate is { } e && e > yearAgo && e <= day),
                ByDepartment = Counts(active.Select(f => f.DepartmentName)),
                ByNationality = Counts(active.Select(f => f.Nationality)),
                ByAge = Counts(active.Select(f => AgeBand(f.Age(day)))),
                ByService = Counts(active.Select(f => ServiceBand(f.YearsOfService(day)))),
                ByContract = Counts(active.Select(f => f.ContractKind?.ToString())),
                MissingNationality = active.Count(f => f.Nationality == null),
                MissingBirthDate = active.Count(f => f.BirthDate == null),
                InactiveWithoutExitDate = facts.Count(f => f.InactiveWithoutDate),
            };
            for (var i = 11; i >= 0; i--)
            {
                var m = MonthEnd(day.AddMonths(-i));
                if (m > day) m = day;
                dto.Trend.Add(new MonthPoint { Month = m.ToString("yyyy-MM"), Value = facts.Count(f => f.ActiveOn(m)) });
            }
            return ResponseDTO.Succeeded(PerformanceCore.Ok, dto);
        }

        // ================================================================== turnover

        public async Task<ResponseDTO> Turnover(string? from, string? to, string? department)
        {
            var end = (PerformanceCore.Date(to) ?? DateTime.Today).Date;
            var start = (PerformanceCore.Date(from) ?? new DateTime(end.Year, end.Month, 1).AddMonths(-11)).Date;
            if (start > end) return ResponseDTO.Error("The start date is after the end date");
            if ((end - start).TotalDays > 366 * 5) return ResponseDTO.Error("Choose a period of five years at most");
            var facts = (await _w.FactsAsync()).Where(f => string.IsNullOrEmpty(department) || f.DepartmentCode == department).ToList();

            var dto = new TurnoverDto { From = start, To = end };
            var cursor = new DateTime(start.Year, start.Month, 1);
            var averages = new List<decimal>();
            while (cursor <= end)
            {
                var mFrom = cursor < start ? start : cursor;
                var mTo = MonthEnd(cursor) > end ? end : MonthEnd(cursor);
                var opening = facts.Count(f => f.ActiveOn(mFrom.AddDays(-1)));
                var closing = facts.Count(f => f.ActiveOn(mTo));
                var exits = facts.Where(f => f.ExitDate is { } e && e >= mFrom && e <= mTo).ToList();
                var avg = (opening + closing) / 2m;
                averages.Add(avg);
                dto.Months.Add(new TurnoverMonthDto
                {
                    Month = cursor.ToString("yyyy-MM"), Opening = opening, Closing = closing, Average = avg,
                    Hires = facts.Count(f => f.Start >= mFrom && f.Start <= mTo),
                    Exits = exits.Count,
                    Voluntary = exits.Count(f => f.ExitKind == SeparationKind.Voluntary),
                    Involuntary = exits.Count(f => f.ExitKind == SeparationKind.Involuntary),
                    Rate = Pct(exits.Count, avg),
                });
                cursor = cursor.AddMonths(1);
            }
            var leavers = facts.Where(f => f.ExitDate is { } e && e >= start && e <= end).ToList();
            dto.AverageHeadcount = averages.Count == 0 ? 0 : Math.Round(averages.Average(), 1);
            dto.Hires = facts.Count(f => f.Start >= start && f.Start <= end);
            dto.Exits = leavers.Count;
            dto.Voluntary = leavers.Count(f => f.ExitKind == SeparationKind.Voluntary);
            dto.Involuntary = leavers.Count(f => f.ExitKind == SeparationKind.Involuntary);
            dto.Other = dto.Exits - dto.Voluntary - dto.Involuntary;
            dto.Rate = Pct(dto.Exits, dto.AverageHeadcount);
            dto.VoluntaryRate = Pct(dto.Voluntary, dto.AverageHeadcount);
            var months = Math.Max(1m, (decimal)((end - start).TotalDays + 1) / 30.4375m);
            dto.AnnualizedRate = Math.Round(dto.Rate * 12 / months, 1);
            dto.EarlyExits = leavers.Count(f => f.YearsOfService(f.ExitDate!.Value) < 1);
            dto.AverageServiceOfLeavers = leavers.Count == 0 ? 0 : Math.Round((decimal)leavers.Average(f => f.YearsOfService(f.ExitDate!.Value)), 1);

            decimal GroupRate(Func<EmployeeFact, bool> pick)
            {
                var g = facts.Where(pick).ToList();
                var avg = (g.Count(f => f.ActiveOn(start.AddDays(-1))) + g.Count(f => f.ActiveOn(end))) / 2m;
                return Pct(g.Count(f => f.ExitDate is { } e && e >= start && e <= end), avg);
            }
            dto.SaudiRate = GroupRate(f => f.IsSaudi);
            dto.NonSaudiRate = GroupRate(f => !f.IsSaudi);

            dto.Departments = facts.GroupBy(f => f.DepartmentName ?? "-").Select(g =>
            {
                var avg = (g.Count(f => f.ActiveOn(start.AddDays(-1))) + g.Count(f => f.ActiveOn(end))) / 2m;
                var ex = g.Where(f => f.ExitDate is { } e && e >= start && e <= end).ToList();
                return new TurnoverDeptDto
                {
                    Department = g.Key, AverageHeadcount = avg, Hires = g.Count(f => f.Start >= start && f.Start <= end), Exits = ex.Count,
                    Voluntary = ex.Count(f => f.ExitKind == SeparationKind.Voluntary), Rate = Pct(ex.Count, avg),
                };
            }).Where(d => d.AverageHeadcount > 0 || d.Exits > 0).OrderByDescending(d => d.Rate).ThenBy(d => d.Department).ToList();
            dto.Reasons = Counts(leavers.Select(f => f.ExitReason));
            return ResponseDTO.Succeeded(PerformanceCore.Ok, dto);
        }

        // ================================================================== Nitaqat

        private static (decimal S, int E) Ratio(IEnumerable<EmployeeFact> active, NitaqatRules rules)
        {
            decimal s = 0;
            var e = 0;
            foreach (var f in active)
            {
                var saudi = f.IsSaudi || (rules.CountGcc && f.IsGcc);
                if (saudi) s += rules.Weight(f).Weight;
                else if (f.Nationality != null) e++;
            }
            return (s, e);
        }

        private static decimal RatioOf(decimal s, int e) => s + e <= 0 ? 0 : Math.Round(s * 100 / (s + e), 2);

        public async Task<ResponseDTO> Nitaqat(string? date)
        {
            var day = (PerformanceCore.Date(date) ?? DateTime.Today).Date;
            var rules = await _w.RulesAsync();
            var facts = await _w.FactsAsync();
            var active = facts.Where(f => f.ActiveOn(day)).ToList();
            var (s, e) = Ratio(active, rules);
            var ratio = RatioOf(s, e);
            var band = rules.Band(ratio);
            var dto = new NitaqatDto
            {
                Date = day,
                Employees = active.Count,
                SaudiWeighted = s,
                NonSaudi = e,
                Ratio = ratio,
                Band = band,
                MissingNationality = active.Count(f => f.Nationality == null),
                Thresholds = new()
                {
                    ["LowGreen"] = rules.LowGreen, ["MidGreen"] = rules.MidGreen, ["HighGreen"] = rules.HighGreen, ["Platinum"] = rules.Platinum,
                },
            };

            // the next band up and what it takes: (S + x) / (S + x + E) ≥ t  ⇒  x ≥ t·E / (1 − t) − S
            var ladder = new List<(string Band, int Threshold)>
            {
                ("LowGreen", rules.LowGreen), ("MidGreen", rules.MidGreen), ("HighGreen", rules.HighGreen), ("Platinum", rules.Platinum),
            }.Where(b => b.Threshold > 0 && b.Threshold < 100).OrderBy(b => b.Threshold).ToList();
            if (rules.Configured)
            {
                var next = ladder.FirstOrDefault(b => b.Threshold > ratio);
                if (next.Band != null)
                {
                    var t = next.Threshold / 100m;
                    dto.NextBand = next.Band;
                    dto.NextBandRatio = next.Threshold;
                    dto.SaudisToNextBand = Math.Max(0, (int)Math.Ceiling(t * e / (1 - t) - s));
                }
                var current = ladder.LastOrDefault(b => b.Threshold <= ratio);
                if (current.Band != null)
                {
                    var t = current.Threshold / 100m;
                    dto.MarginSaudis = Math.Max(0, (int)Math.Floor(s - t * e / (1 - t)));
                }
            }

            foreach (var f in active.Where(f => f.IsSaudi || (rules.CountGcc && f.IsGcc)).OrderBy(f => f.DepartmentName).ThenBy(f => f.Name))
            {
                var (weight, rule) = rules.Weight(f);
                dto.SaudiHeads++;
                if (rule is "LowSalaryHalf" or "LowSalaryNone") dto.LowSalarySaudis++;
                if (f.IsDisabled) dto.DisabledSaudis++;
                dto.Saudis.Add(new NitaqatEmployeeDto
                {
                    UserId = f.UserId, Code = f.Code, Name = f.Name, Department = f.DepartmentName, Nationality = f.Nationality,
                    IsDisabled = f.IsDisabled, TotalSalary = f.TotalSalary, Weight = weight, Rule = rule,
                });
            }
            dto.ByDepartment = active.GroupBy(f => f.DepartmentName ?? "-").Select(g =>
            {
                var (gs, ge) = Ratio(g, rules);
                return new CountRow { Key = g.Key, Count = g.Count(), Percent = RatioOf(gs, ge) };
            }).OrderByDescending(r => r.Count).ToList();
            for (var i = 11; i >= 0; i--)
            {
                var m = MonthEnd(day.AddMonths(-i));
                if (m > day) m = day;
                var (ms, me) = Ratio(facts.Where(f => f.ActiveOn(m)), rules);
                dto.Trend.Add(new MonthPoint { Month = m.ToString("yyyy-MM"), Value = RatioOf(ms, me) });
            }
            return ResponseDTO.Succeeded(PerformanceCore.Ok, dto);
        }

        // ================================================================== payroll

        public async Task<ResponseDTO> Payroll(string? department)
        {
            var day = DateTime.Today;
            var active = (await _w.FactsAsync())
                .Where(f => f.ActiveOn(day) && (string.IsNullOrEmpty(department) || f.DepartmentCode == department)).ToList();
            var paid = active.Where(f => f.TotalSalary > 0).ToList();
            decimal Avg(IEnumerable<EmployeeFact> list)
            {
                var l = list.Where(f => f.TotalSalary > 0).ToList();
                return l.Count == 0 ? 0 : Math.Round(l.Average(f => f.TotalSalary), 2);
            }
            var codes = paid.SelectMany(f => f.Lines.Keys).Distinct().OrderBy(k => k).ToList();
            var dto = new PayrollDto
            {
                Employees = active.Count,
                TotalBasic = paid.Sum(f => f.Basic),
                Total = paid.Sum(f => f.TotalSalary),
                Average = Avg(paid),
                AverageSaudi = Avg(paid.Where(f => f.IsSaudi)),
                AverageNonSaudi = Avg(paid.Where(f => !f.IsSaudi)),
                AverageMale = Avg(paid.Where(f => f.Gender == UserGender.Male)),
                AverageFemale = Avg(paid.Where(f => f.Gender == UserGender.Female)),
                WithoutSalary = active.Count - paid.Count,
                Codes = codes,
                ByCode = codes.ToDictionary(c => c, c => paid.Sum(f => f.Lines.GetValueOrDefault(c))),
                Departments = paid.GroupBy(f => f.DepartmentName ?? "-").Select(g => new PayrollDeptDto
                {
                    Department = g.Key, Employees = g.Count(), Basic = g.Sum(f => f.Basic), Total = g.Sum(f => f.TotalSalary),
                    Average = Math.Round(g.Average(f => f.TotalSalary), 2),
                    Lines = codes.ToDictionary(c => c, c => g.Sum(f => f.Lines.GetValueOrDefault(c))),
                }).OrderByDescending(d => d.Total).ToList(),
            };
            var bands = new (string Key, decimal Min, decimal Max)[]
            {
                ("<4000", 0, 4000), ("4000-7999", 4000, 8000), ("8000-14999", 8000, 15000), ("15000-24999", 15000, 25000), ("25000+", 25000, decimal.MaxValue),
            };
            dto.Bands = bands.Select(b =>
            {
                var n = paid.Count(f => f.TotalSalary >= b.Min && f.TotalSalary < b.Max);
                return new CountRow { Key = b.Key, Count = n, Percent = Pct(n, paid.Count) };
            }).ToList();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, dto);
        }

        // ================================================================== learning and talent

        public async Task<ResponseDTO> LearningTalent(int? year)
        {
            var y = year is >= 2000 and <= 2100 ? year.Value : DateTime.Today.Year;
            var yStart = new DateTime(y, 1, 1);
            var yEnd = new DateTime(y, 12, 31);
            var asOf = yEnd > DateTime.Today ? DateTime.Today : yEnd;
            var facts = await _w.FactsAsync();
            var byId = facts.ToDictionary(f => f.UserId);
            var active = facts.Where(f => f.ActiveOn(asOf)).ToList();
            var db = _w.Db;

            var records = await db.LearningRecords.AsNoTracking().Where(r => r.CompletedOn >= yStart && r.CompletedOn <= yEnd)
                .Select(r => new { r.UserId, r.CompletedOn, r.Hours }).ToListAsync();
            var dto = new LearningTalentDto
            {
                Year = y,
                TrainingHours = records.Sum(r => r.Hours),
                TrainedEmployees = records.Select(r => r.UserId).Distinct().Count(),
            };
            dto.HoursPerEmployee = active.Count == 0 ? 0 : Math.Round(dto.TrainingHours / active.Count, 1);
            dto.TrainedPercent = Pct(records.Select(r => r.UserId).Distinct().Count(id => active.Any(a => a.UserId == id)), active.Count);
            var hoursByUser = records.GroupBy(r => r.UserId).ToDictionary(g => g.Key, g => g.Sum(r => r.Hours));
            dto.HoursByDepartment = active.GroupBy(f => f.DepartmentName ?? "-").Select(g =>
            {
                var hours = g.Sum(f => hoursByUser.GetValueOrDefault(f.UserId));
                return new DeptHoursDto { Department = g.Key, Employees = g.Count(), Hours = hours, PerEmployee = Math.Round(hours / g.Count(), 1) };
            }).OrderByDescending(d => d.PerEmployee).ToList();
            for (var m = 1; m <= 12; m++)
                dto.HoursTrend.Add(new MonthPoint { Month = $"{y}-{m:00}", Value = records.Where(r => r.CompletedOn.Month == m).Sum(r => r.Hours) });

            var mandatory = await db.Enrollments.AsNoTracking()
                .Where(en => en.Source == EnrollmentSource.LearningPlan && en.CreatedAt >= yStart && en.CreatedAt <= yEnd.AddDays(1)
                             && en.Status != EnrollmentStatus.Cancelled && en.Status != EnrollmentStatus.Rejected)
                .Select(en => en.Status).ToListAsync();
            dto.MandatoryAssignments = mandatory.Count;
            dto.MandatoryCompliance = Pct(mandatory.Count(s => s == EnrollmentStatus.Completed), mandatory.Count);

            // talent: the latest closed review of the year (else the latest review)
            var review = await db.TalentReviews.AsNoTracking().Where(r => r.Status == TalentReviewStatus.Closed)
                             .OrderByDescending(r => r.ClosedAt).FirstOrDefaultAsync()
                         ?? await db.TalentReviews.AsNoTracking().OrderByDescending(r => r.Id).FirstOrDefaultAsync();
            if (review != null)
            {
                dto.ReviewName = review.Name;
                var entries = await db.TalentReviewEntries.AsNoTracking().Where(en => en.ReviewId == review.Id).ToListAsync();
                foreach (var en in entries)
                    if (TalentReviewService.BoxOf(en.FinalPerformance ?? en.ManagerPerformance, en.FinalPotential ?? en.ManagerPotential) is { } box)
                        dto.NineBox[box]++;
                var keys = entries.Where(en => en.IsKeyTalent && byId.TryGetValue(en.UserId, out var f) && f.ActiveOn(asOf)).ToList();
                dto.KeyTalents = keys.Count;
                dto.KeyTalentsAtRisk = keys.Count(en => en.RiskOfLoss == TalentLevel.High);
            }
            var positions = await db.CriticalPositions.AsNoTracking().Where(p => p.IsActive)
                .Select(p => new { p.Id, Ready = p.Successors.Count(s => s.Status == SuccessorStatus.Approved) }).ToListAsync();
            dto.CriticalPositions = positions.Count;
            dto.SuccessionCoverage = Pct(positions.Count(p => p.Ready > 0), positions.Count);
            dto.InternalMoves = await db.EmployeeActions.AsNoTracking()
                .CountAsync(a => a.Kind == EmployeeActionKind.Promotion && a.AppliedAt != null && a.EffectiveDate >= yStart && a.EffectiveDate <= yEnd);
            return ResponseDTO.Succeeded(PerformanceCore.Ok, dto);
        }

        // ================================================================== workforce data

        public async Task<ResponseDTO> Workforce(string? search, bool missingOnly)
        {
            var today = DateTime.Today;
            var rows = (await _w.FactsAsync()).Where(f => f.Status == UserStatus.Active && (f.ExitDate == null || f.ExitDate > today))
                .Where(f => !missingOnly || f.Nationality == null)
                .Where(f => string.IsNullOrWhiteSpace(search) || f.Name.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)
                            || (f.Code ?? "").Contains(search.Trim(), StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f.Nationality == null ? 0 : 1).ThenBy(f => f.DepartmentName).ThenBy(f => f.Name)
                .Select(f => new WorkforceRowDto
                {
                    UserId = f.UserId, Code = f.Code, Name = f.Name, Department = f.DepartmentName, Nationality = f.Nationality,
                    IsDisabled = f.IsDisabled, IsSaudi = f.IsSaudi,
                }).ToList();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, rows);
        }

        public async Task<ResponseDTO> SaveWorkforce(SaveWorkforceDto dto, int byUserId)
        {
            if (dto.Rows.Count == 0) return ResponseDTO.Error("Nothing to save");
            if (dto.Rows.Count > 5000) return ResponseDTO.Error("Save 5000 employees at most at once");
            var errors = new List<string>();
            var ids = dto.Rows.Select(r => r.UserId).Distinct().ToList();
            var users = await _w.Db.Users.Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id);
            var changed = 0;
            foreach (var r in dto.Rows)
            {
                if (!users.TryGetValue(r.UserId, out var u)) { errors.Add($"Employee {r.UserId} not found"); continue; }
                var nat = string.IsNullOrWhiteSpace(r.Nationality) ? null : Nationalities.Normalize(r.Nationality);
                if (!string.IsNullOrWhiteSpace(r.Nationality) && nat == null) { errors.Add($"{r.Code ?? r.Name}: unknown nationality"); continue; }
                if (u.Nationality == nat && u.IsDisabled == r.IsDisabled) continue;
                u.Nationality = nat;
                u.IsDisabled = r.IsDisabled;
                changed++;
            }
            if (errors.Count > 0) return PerformanceCore.Fail(errors);
            await _w.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", changed);
        }

        public Task<byte[]> WorkforceTemplateAsync()
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Workforce");
            ws.Cell(1, 1).Value = "EmployeeCode";
            ws.Cell(1, 2).Value = "Nationality";
            ws.Cell(1, 3).Value = "Disabled";
            ws.Cell(2, 1).Value = "1001";
            ws.Cell(2, 2).Value = "SA";
            ws.Cell(2, 3).Value = "No";
            ws.Range(1, 1, 1, 3).Style.Font.Bold = true;
            var codes = wb.Worksheets.Add("Codes");
            codes.Cell(1, 1).Value = "ISO code (Arabic or English names are accepted too)";
            var row = 2;
            foreach (var code in Nationalities.Common) codes.Cell(row++, 1).Value = code;
            ws.Columns().AdjustToContents();
            codes.Columns().AdjustToContents();
            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return Task.FromResult(ms.ToArray());
        }

        public async Task<ResponseDTO> ImportWorkforce(Stream file, int byUserId)
        {
            XLWorkbook wb;
            try { wb = new XLWorkbook(file); }
            catch { return ResponseDTO.Error("The file is not a valid Excel workbook"); }
            using (wb)
            {
                var ws = wb.Worksheets.First();
                var users = await _w.Db.Users.Where(u => u.UniqueId != null).ToListAsync();
                var byCode = users.GroupBy(u => u.UniqueId!.Trim(), StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
                var errors = new List<string>();
                var updates = new List<(LoqaHR.Access.Identity.AppUser User, string? Nat, bool? Disabled)>();
                var last = ws.LastRowUsed()?.RowNumber() ?? 1;
                if (last > 10001) return ResponseDTO.Error("Import 10000 rows at most at once");
                for (var r = 2; r <= last; r++)
                {
                    var code = ws.Cell(r, 1).GetString().Trim();
                    var natText = ws.Cell(r, 2).GetString().Trim();
                    var disText = ws.Cell(r, 3).GetString().Trim().ToLowerInvariant();
                    if (code.Length == 0 && natText.Length == 0) continue;
                    if (!byCode.TryGetValue(code, out var u)) { errors.Add($"Row {r}: employee code {code} not found"); continue; }
                    string? nat = null;
                    if (natText.Length > 0)
                    {
                        nat = Nationalities.Normalize(natText);
                        if (nat == null) { errors.Add($"Row {r}: unknown nationality {natText}"); continue; }
                    }
                    bool? disabled = disText switch
                    {
                        "" => null,
                        "yes" or "y" or "true" or "1" or "نعم" => true,
                        "no" or "n" or "false" or "0" or "لا" => false,
                        _ => null,
                    };
                    if (disText.Length > 0 && disabled == null) { errors.Add($"Row {r}: Disabled must be Yes or No"); continue; }
                    updates.Add((u, nat, disabled));
                }
                if (errors.Count > 0) return PerformanceCore.Fail(errors.Take(50).ToList());
                foreach (var (u, nat, disabled) in updates)
                {
                    if (nat != null) u.Nationality = nat;
                    if (disabled.HasValue) u.IsDisabled = disabled.Value;
                }
                await _w.Db.SaveChangesAsync();
                return ResponseDTO.Succeeded("Saved", updates.Count);
            }
        }
    }
}
