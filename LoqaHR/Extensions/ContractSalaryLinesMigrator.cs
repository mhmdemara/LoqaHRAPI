using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Services.Employee;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LoqaHRAPI.Extensions
{
    /// <summary>
    /// One-time move of the old contract salary columns (BasicSalary, HousingAllowance, TransportAllowance,
    /// OtherAllowances) to salary lines with the codes BASIC, HOUSING, TRANSPORT and OTHER of each company.
    /// Runs at start-up; only contracts that still have a value in an old column are touched, and the old
    /// columns are emptied afterwards, so it does nothing once done.
    /// </summary>
    public class ContractSalaryLinesMigrator : IHostedService
    {
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<ContractSalaryLinesMigrator> _logger;

        public ContractSalaryLinesMigrator(IServiceScopeFactory scopes, ILogger<ContractSalaryLinesMigrator> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

        public async Task StartAsync(CancellationToken ct)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var moved = await MigrateAsync(db, ct);
                if (moved > 0) _logger.LogInformation("Moved the salary of {Count} contracts to salary lines", moved);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Moving the contract salaries to salary lines failed");
            }
        }

        private static async Task<int> MigrateAsync(AppDbContext db, CancellationToken ct)
        {
            var contracts = await db.EmployeeContracts.IgnoreQueryFilters()
                .Where(c => c.BasicSalary != null || c.HousingAllowance != null || c.TransportAllowance != null || c.OtherAllowances != null)
                .ToListAsync(ct);
            if (contracts.Count == 0) return 0;

            foreach (var company in contracts.GroupBy(c => c.TenantId))
            {
                var tenant = company.Key;
                await SalaryCodeRepo.EnsureDefaultsAsync(db, tenant);
                var codes = await db.SalaryCodes.IgnoreQueryFilters().Where(s => s.TenantId == tenant).ToListAsync(ct);

                SalaryCodeModel CodeFor(string code)
                {
                    if (code == "BASIC" && codes.FirstOrDefault(c => c.IsBasic) is { } basic) return basic;
                    var found = codes.FirstOrDefault(c => c.Code == code);
                    if (found != null) return found;
                    var d = SalaryCodeRepo.Defaults.First(x => x.Code == code);
                    found = new SalaryCodeModel { TenantId = tenant, Code = d.Code, Name = d.Name, IsBasic = d.IsBasic && !codes.Any(c => c.IsBasic), IsActive = true, SortOrder = d.Order };
                    db.SalaryCodes.Add(found);
                    codes.Add(found);
                    return found;
                }

                var ids = company.Select(c => c.Id).ToList();
                var withLines = await db.EmployeeContractSalaryLines.IgnoreQueryFilters()
                    .Where(l => ids.Contains(l.ContractId)).Select(l => l.ContractId).Distinct().ToListAsync(ct);

                foreach (var c in company)
                {
                    if (!withLines.Contains(c.Id))
                    {
                        void Add(string code, decimal? amount)
                        {
                            if (amount is > 0) c.SalaryLines.Add(new EmployeeContractSalaryLineModel { TenantId = tenant, SalaryCode = CodeFor(code), Amount = amount.Value });
                        }
                        Add("BASIC", c.BasicSalary);
                        Add("HOUSING", c.HousingAllowance);
                        Add("TRANSPORT", c.TransportAllowance);
                        Add("OTHER", c.OtherAllowances);
                    }
                    c.BasicSalary = c.HousingAllowance = c.TransportAllowance = c.OtherAllowances = null;
                }
                await db.SaveChangesAsync(ct);
            }
            return contracts.Count;
        }
    }

    /// <summary>
    /// One-time creation of salary lines for job offer versions and hiring records saved before salary codes,
    /// from their fixed amounts (basic, housing, transportation, other). Only rows with an amount and no line
    /// are touched, so it does nothing once done. The fixed amounts stay (they are the totals of the lines).
    /// </summary>
    public class RecruitmentSalaryLinesMigrator : IHostedService
    {
        private const int Batch = 500;
        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<RecruitmentSalaryLinesMigrator> _logger;

        public RecruitmentSalaryLinesMigrator(IServiceScopeFactory scopes, ILogger<RecruitmentSalaryLinesMigrator> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

        public async Task StartAsync(CancellationToken ct)
        {
            try
            {
                var total = 0;
                for (var round = 0; round < 1000; round++)
                {
                    using var scope = _scopes.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var n = await VersionsAsync(db, ct) + await HiresAsync(db, ct);
                    total += n;
                    if (n == 0) break;
                }
                if (total > 0) _logger.LogInformation("Created salary lines for {Count} job offers / hiring records", total);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Creating salary lines for job offers and hiring records failed");
            }
        }

        private static async Task<int> VersionsAsync(AppDbContext db, CancellationToken ct)
        {
            var rows = await db.JobOfferVersions.IgnoreQueryFilters()
                .Where(v => (v.BasicSalary > 0 || v.HousingAllowance > 0 || v.TransportationAllowance > 0 || v.OtherAllowances > 0)
                            && !db.RecruitmentSalaryLines.IgnoreQueryFilters().Any(l => l.OfferVersionId == v.Id))
                .OrderBy(v => v.Id).Take(Batch).ToListAsync(ct);
            foreach (var v in rows)
            {
                var lines = await LoqaHR.Services.Recruitment.RecruitmentSalary.FromAmountsAsync(db, v.TenantId, v.BasicSalary, v.HousingAllowance, v.TransportationAllowance, v.OtherAllowances);
                if (lines.Count == 0) lines.Add(Placeholder(db, v.TenantId));
                foreach (var l in lines) { l.OfferVersionId = v.Id; db.RecruitmentSalaryLines.Add(l); }
            }
            if (rows.Count > 0) await db.SaveChangesAsync(ct);
            return rows.Count;
        }

        private static async Task<int> HiresAsync(AppDbContext db, CancellationToken ct)
        {
            var rows = await db.HiringRecords.IgnoreQueryFilters()
                .Where(h => (h.BasicSalary > 0 || h.HousingAllowance > 0 || h.TransportationAllowance > 0 || h.OtherAllowances > 0)
                            && !db.RecruitmentSalaryLines.IgnoreQueryFilters().Any(l => l.HiringRecordId == h.Id))
                .OrderBy(h => h.Id).Take(Batch).ToListAsync(ct);
            foreach (var h in rows)
            {
                var lines = await LoqaHR.Services.Recruitment.RecruitmentSalary.FromAmountsAsync(db, h.TenantId, h.BasicSalary, h.HousingAllowance, h.TransportationAllowance, h.OtherAllowances);
                if (lines.Count == 0) lines.Add(Placeholder(db, h.TenantId));
                foreach (var l in lines) { l.HiringRecordId = h.Id; db.RecruitmentSalaryLines.Add(l); }
            }
            if (rows.Count > 0) await db.SaveChangesAsync(ct);
            return rows.Count;
        }

        /// <summary>Never expected (every company has salary codes); keeps the loop from picking the row again.</summary>
        private static LoqaHR.Access.Models.Recruitment.RecruitmentSalaryLineModel Placeholder(AppDbContext db, int tenantId)
        {
            var code = db.SalaryCodes.IgnoreQueryFilters().Where(c => c.TenantId == tenantId).OrderByDescending(c => c.IsBasic).First();
            return LoqaHR.Services.Recruitment.RecruitmentSalary.Line(code, 0, tenantId);
        }
    }
}
