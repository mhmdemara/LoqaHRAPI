using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using LoqaHR.Services.Employee;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoqaHR.Services.BackgroundJobs.Jobs
{
    /// <summary>
    /// Applies approved promotions / terminations / rehires whose effective date has come (company by company).
    /// Seeded as the recurring job "employee-actions" (daily, just after midnight Riyadh).
    /// </summary>
    [JobName("employee.apply-actions")]
    public class EmployeeActionsPayload
    {
    }

    public class EmployeeActionsJob : IJobHandler<EmployeeActionsPayload>
    {
        private readonly AppDbContext _db;
        private readonly IServiceProvider _services;

        public EmployeeActionsJob(AppDbContext db, IServiceProvider services)
        {
            _db = db;
            _services = services;
        }

        public async Task HandleAsync(EmployeeActionsPayload payload, JobContext context, CancellationToken ct)
        {
            var today = DateTime.Now.Date;
            var tenants = await _db.EmployeeActions.IgnoreQueryFilters()
                .Where(a => a.Status == RequestStatus.Approved && a.AppliedAt == null && a.EffectiveDate <= today)
                .Select(a => a.TenantId).Distinct().ToListAsync(ct);
            var applied = 0;
            foreach (var tenant in tenants)
            {
                await TenantScope.RunAsync(_services, tenant, async sp =>
                {
                    applied += await sp.GetRequiredService<IEmployeeActionService>().ApplyDueAsync();
                });
            }
            context.Result = new { companies = tenants.Count, applied };
        }
    }
}
