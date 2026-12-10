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
}
