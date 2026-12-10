using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models.EmployeeRelations;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using LoqaHR.Services.EmployeeRelations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoqaHR.Services.BackgroundJobs.Jobs
{
    /// <summary>
    /// Daily, company by company: reminds the employees who did not acknowledge a published policy, once
    /// every Employee.ErPolicyReminderDays (3). Seeded as the recurring job "er-policy-reminders".
    /// </summary>
    [JobName("employee-relations.policy-reminders")]
    public class ErPolicyRemindersPayload
    {
    }

    public class ErPolicyRemindersJob : IJobHandler<ErPolicyRemindersPayload>
    {
        private readonly AppDbContext _db;
        private readonly IServiceProvider _services;

        public ErPolicyRemindersJob(AppDbContext db, IServiceProvider services)
        {
            _db = db;
            _services = services;
        }

        public async Task HandleAsync(ErPolicyRemindersPayload payload, JobContext context, CancellationToken ct)
        {
            var since = DateTime.UtcNow.AddDays(-1);
            var tenants = await _db.ErPolicies.IgnoreQueryFilters()
                .Where(p => p.Status == PolicyStatus.Published && p.RequiresAcknowledgement && p.PublishedAt < since)
                .Select(p => p.TenantId).Distinct().ToListAsync(ct);
            var sent = 0;
            foreach (var tenant in tenants)
            {
                await TenantScope.RunAsync(_services, tenant, async sp =>
                {
                    var core = sp.GetRequiredService<ErCore>();
                    var (_, _, _, _, every) = await core.SettingsAsync();
                    var policies = await core.Db.ErPolicies.Where(p => p.Status == PolicyStatus.Published && p.RequiresAcknowledgement && p.PublishedAt < since).ToListAsync(ct);
                    foreach (var p in policies) sent += await ErPolicyService.RemindAsync(core, p, every);
                });
            }
            context.Result = new { companies = tenants.Count, reminders = sent };
        }
    }
}
