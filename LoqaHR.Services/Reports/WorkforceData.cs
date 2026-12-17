using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Services.Settings;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Reports
{
    public enum SeparationKind
    {
        Voluntary,
        Involuntary,
        Other,
    }

    /// <summary>One employee as the reports see him: dates, organisation, nationality and salary.</summary>
    public sealed class EmployeeFact
    {
        public int UserId { get; init; }
        public string? Code { get; init; }
        public string Name { get; init; } = "";
        public string? JobTitle { get; init; }
        public string? DepartmentCode { get; init; }
        public string? DepartmentName { get; init; }
        public string? BusinessUnitCode { get; init; }
        /// <summary>The team (company dashboard "employees by team")</summary>
        public string? TeamName { get; init; }
        public int? ManagerId { get; init; }
        public string? ManagerName { get; set; }
        public UserGender Gender { get; init; }
        public string? Nationality { get; init; }
        public bool IsSaudi { get; init; }
        public bool IsGcc { get; init; }
        public bool IsDisabled { get; init; }
        public DateTime? BirthDate { get; init; }
        public DateTime Start { get; init; }
        public UserStatus Status { get; init; }

        /// <summary>Exit date (termination, approved resignation or suspension date).</summary>
        public DateTime? ExitDate { get; set; }
        public string? ExitReason { get; set; }
        public SeparationKind? ExitKind { get; set; }

        public ContractKind? ContractKind { get; set; }
        public DateTime? ContractEnd { get; set; }
        public decimal Basic { get; set; }
        public decimal TotalSalary { get; set; }

        /// <summary>Salary lines of the active contract by salary code.</summary>
        public Dictionary<string, decimal> Lines { get; } = new();

        /// <summary>Inactive in the system but no exit date anywhere.</summary>
        public bool InactiveWithoutDate => Status != UserStatus.Active && ExitDate == null;

        public bool ActiveOn(DateTime day) => Start.Date <= day.Date && (ExitDate == null || ExitDate.Value.Date > day.Date) && !InactiveWithoutDate;

        public double YearsOfService(DateTime day) => Math.Max(0, ((ExitDate is { } e && e < day ? e : day) - Start).TotalDays / 365.25);

        public int? Age(DateTime day) => BirthDate is { } b ? (int)((day - b).TotalDays / 365.25) : null;
    }

    public sealed class NitaqatRules
    {
        public int Platinum { get; init; }
        public int HighGreen { get; init; }
        public int MidGreen { get; init; }
        public int LowGreen { get; init; }
        public decimal FullSalary { get; init; }
        public bool HalfBelow { get; init; }
        public int DisabledWeight { get; init; }
        public bool CountGcc { get; init; }

        public bool Configured => LowGreen > 0;

        /// <summary>How much a Saudi employee counts, and why.</summary>
        public (decimal Weight, string Rule) Weight(EmployeeFact e)
        {
            var saudi = e.IsSaudi || (CountGcc && e.IsGcc);
            if (!saudi) return (0, "NonSaudi");
            var full = FullSalary <= 0 || e.TotalSalary >= FullSalary;
            if (!full) return HalfBelow ? (0.5m, "LowSalaryHalf") : (0, "LowSalaryNone");
            return e.IsDisabled ? (DisabledWeight, "Disabled") : (1, "Full");
        }

        public string Band(decimal ratio)
        {
            if (!Configured) return "NotSet";
            if (Platinum > 0 && ratio >= Platinum) return "Platinum";
            if (HighGreen > 0 && ratio >= HighGreen) return "HighGreen";
            if (MidGreen > 0 && ratio >= MidGreen) return "MidGreen";
            if (ratio >= LowGreen) return "LowGreen";
            return "Red";
        }
    }

    /// <summary>Loads the company's workforce once per request for the reports and the report builder.</summary>
    public class WorkforceData
    {
        private readonly AppDbContext _db;
        private readonly ITenantSettings _settings;
        private List<EmployeeFact>? _facts;

        public WorkforceData(AppDbContext db, ITenantSettings settings)
        {
            _db = db;
            _settings = settings;
        }

        public AppDbContext Db => _db;

        public async Task<NitaqatRules> RulesAsync()
        {
            var s = await _settings.CurrentAsync();
            return new NitaqatRules
            {
                Platinum = s.Int(TenantSettingsCatalog.Keys.NitaqatPlatinum),
                HighGreen = s.Int(TenantSettingsCatalog.Keys.NitaqatHighGreen),
                MidGreen = s.Int(TenantSettingsCatalog.Keys.NitaqatMidGreen),
                LowGreen = s.Int(TenantSettingsCatalog.Keys.NitaqatLowGreen),
                FullSalary = s.Int(TenantSettingsCatalog.Keys.NitaqatFullSalary),
                HalfBelow = s.Bool(TenantSettingsCatalog.Keys.NitaqatHalfBelow),
                DisabledWeight = s.Int(TenantSettingsCatalog.Keys.NitaqatDisabledWeight),
                CountGcc = s.Bool(TenantSettingsCatalog.Keys.NitaqatCountGcc),
            };
        }

        public static SeparationKind KindOf(TerminationReason? r) => r switch
        {
            TerminationReason.Resignation => SeparationKind.Voluntary,
            TerminationReason.ByEmployer or TerminationReason.ProbationNotPassed or TerminationReason.EndOfContract => SeparationKind.Involuntary,
            _ => SeparationKind.Other,
        };

        public async Task<List<EmployeeFact>> FactsAsync()
        {
            if (_facts != null) return _facts;
            var depts = await _db.Departments.AsNoTracking().ToDictionaryAsync(d => d.Code, d => d.Name);
            var users = await _db.Users.AsNoTracking()
                .Select(u => new
                {
                    u.Id, u.UniqueId, u.FirstName, u.LastName, u.JobName, u.DepartmentCode, TeamName = u.Team != null ? u.Team.Name : null, u.BusinessUnitCode, u.ParentId, u.Gender,
                    u.Nationality, u.IsDisabled, u.DateOfBirth, u.DateOfJoining, u.CreatedAt, u.Status, u.SuspendedDate, u.BaseSalary,
                })
                .ToListAsync();
            var facts = users.Select(u => new EmployeeFact
            {
                UserId = u.Id, Code = u.UniqueId, Name = $"{u.FirstName} {u.LastName}".Trim(), JobTitle = u.JobName,
                DepartmentCode = string.IsNullOrWhiteSpace(u.DepartmentCode) ? null : u.DepartmentCode,
                DepartmentName = u.DepartmentCode != null && depts.TryGetValue(u.DepartmentCode, out var dn) ? dn : u.DepartmentCode,
                BusinessUnitCode = string.IsNullOrWhiteSpace(u.BusinessUnitCode) ? null : u.BusinessUnitCode,
                TeamName = u.TeamName,
                ManagerId = u.ParentId, Gender = u.Gender, Nationality = Nationalities.Normalize(u.Nationality),
                IsSaudi = Nationalities.IsSaudi(u.Nationality), IsGcc = Nationalities.IsGcc(u.Nationality), IsDisabled = u.IsDisabled,
                BirthDate = u.DateOfBirth, Start = (u.DateOfJoining ?? u.CreatedAt).Date, Status = u.Status,
                Basic = u.BaseSalary ?? 0, TotalSalary = u.BaseSalary ?? 0,
                ExitDate = u.Status != UserStatus.Active && u.SuspendedDate is { } sd && sd.Year < 9000 ? sd.Date : null,
                ExitReason = u.Status != UserStatus.Active && u.SuspendedDate is { } sd2 && sd2.Year < 9000 ? "Suspended" : null,
                ExitKind = u.Status != UserStatus.Active && u.SuspendedDate is { } sd3 && sd3.Year < 9000 ? SeparationKind.Other : null,
            }).ToList();
            var byId = facts.ToDictionary(f => f.UserId);
            foreach (var f in facts)
                if (f.ManagerId is { } m && byId.TryGetValue(m, out var mgr)) f.ManagerName = mgr.Name;

            // exits: applied terminations first, then approved resignations without a termination
            var terminations = await _db.EmployeeActions.AsNoTracking()
                .Where(a => a.Kind == EmployeeActionKind.Termination && (a.AppliedAt != null || a.Status == RequestStatus.Approved))
                .Select(a => new { a.UserId, a.EffectiveDate, a.TerminationReason }).ToListAsync();
            foreach (var t in terminations.OrderBy(t => t.EffectiveDate))
                if (byId.TryGetValue(t.UserId, out var f))
                {
                    f.ExitDate = t.EffectiveDate.Date;
                    f.ExitReason = (t.TerminationReason ?? TerminationReason.Other).ToString();
                    f.ExitKind = KindOf(t.TerminationReason);
                }
            var resignations = await _db.ResignationRequest!.AsNoTracking().Where(r => r.Status == RequestStatus.Approved)
                .Select(r => new { r.UserId, r.LastWorkingDate }).ToListAsync();
            var terminated = terminations.Select(t => t.UserId).ToHashSet();
            foreach (var r in resignations.OrderBy(r => r.LastWorkingDate))
                if (!terminated.Contains(r.UserId) && byId.TryGetValue(r.UserId, out var f))
                {
                    f.ExitDate = r.LastWorkingDate.Date;
                    f.ExitReason = TerminationReason.Resignation.ToString();
                    f.ExitKind = SeparationKind.Voluntary;
                }
            // a rehire after the exit: the person is back
            foreach (var f in facts.Where(f => f.Status == UserStatus.Active && f.ExitDate is { } e && e < f.Start))
            {
                f.ExitDate = null;
                f.ExitReason = null;
                f.ExitKind = null;
            }

            // salary from the current (else the latest) contract
            var today = DateTime.Today;
            var contracts = await _db.EmployeeContracts.AsNoTracking().Include(c => c.SalaryLines).ThenInclude(l => l.SalaryCode)
                .OrderBy(c => c.StartDate).ToListAsync();
            foreach (var g in contracts.GroupBy(c => c.UserId))
            {
                if (!byId.TryGetValue(g.Key, out var f)) continue;
                var c = g.Where(x => x.Status != ContractStatus.Ended && x.StartDate <= today && (x.EndDate == null || x.EndDate >= today)).LastOrDefault()
                        ?? g.Last();
                f.ContractKind = c.Kind;
                f.ContractEnd = c.EndDate;
                if (c.SalaryLines.Count > 0)
                {
                    foreach (var l in c.SalaryLines)
                    {
                        var key = l.SalaryCode?.Name ?? l.SalaryCode?.Code ?? $"#{l.SalaryCodeId}";
                        f.Lines[key] = f.Lines.GetValueOrDefault(key) + l.Amount;
                    }
                    f.Basic = c.SalaryLines.Where(l => l.SalaryCode?.IsBasic == true).Sum(l => l.Amount);
                    f.TotalSalary = c.SalaryLines.Sum(l => l.Amount);
                }
                else
                {
                    f.Basic = c.BasicSalary ?? f.Basic;
                    f.TotalSalary = (c.BasicSalary ?? 0) + (c.HousingAllowance ?? 0) + (c.TransportAllowance ?? 0) + (c.OtherAllowances ?? 0);
                    if (f.TotalSalary == 0) f.TotalSalary = f.Basic;
                    if (c.BasicSalary > 0) f.Lines["Basic"] = c.BasicSalary.Value;
                    if (c.HousingAllowance > 0) f.Lines["Housing"] = c.HousingAllowance.Value;
                    if (c.TransportAllowance > 0) f.Lines["Transport"] = c.TransportAllowance.Value;
                    if (c.OtherAllowances > 0) f.Lines["Other"] = c.OtherAllowances.Value;
                }
            }
            return _facts = facts;
        }
    }
}
