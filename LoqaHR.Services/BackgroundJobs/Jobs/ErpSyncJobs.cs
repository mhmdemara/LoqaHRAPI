using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models.Integration;
using LoqaHR.Services.Asset;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using LoqaHR.Services.Integration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoqaHR.Services.BackgroundJobs.Jobs
{
    /// <summary>
    /// Sends the D365 outbox (approved leaves, loans, resignations → EOS, bank installations, clearances,
    /// business trips and asset changes), company by company, each with its own ERP connection.
    /// Seeded as the recurring job "erp-outbox" (every 10 minutes).
    /// </summary>
    [JobName("erp.outbox-push")]
    public class ErpOutboxPushPayload
    {
        /// <summary>Optional: one company only.</summary>
        public int? TenantId { get; set; }

        /// <summary>Records per company per run.</summary>
        public int MaxRecords { get; set; } = 100;
    }

    public class ErpOutboxPushJob : IJobHandler<ErpOutboxPushPayload>
    {
        private readonly AppDbContext _db;
        private readonly IServiceProvider _services;

        public ErpOutboxPushJob(AppDbContext db, IServiceProvider services)
        {
            _db = db;
            _services = services;
        }

        public async Task HandleAsync(ErpOutboxPushPayload payload, JobContext context, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            var tenants = await _db.ErpOutbox.IgnoreQueryFilters()
                .Where(x => x.Status == ErpOutboxStatus.Pending && x.NextAttemptAt <= now)
                .Where(x => payload.TenantId == null || x.TenantId == payload.TenantId)
                .Select(x => x.TenantId).Distinct().ToListAsync(ct);

            int sent = 0, failed = 0, retrying = 0;
            var errors = new List<string>();
            foreach (var tenant in tenants)
            {
                if (ct.IsCancellationRequested) break;
                try
                {
                    await TenantScope.RunAsync(_services, tenant, async sp =>
                    {
                        var r = await sp.GetRequiredService<IErpOutboxService>().ProcessDueAsync(payload.MaxRecords > 0 ? payload.MaxRecords : 100, ct);
                        sent += r.Sent;
                        failed += r.Failed;
                        retrying += r.Retrying;
                    });
                }
                catch (Exception ex)
                {
                    // one company's ERP problem must not stop the others
                    errors.Add($"company {tenant}: {ex.Message}");
                }
            }
            context.Result = new { companies = tenants.Count, sent, failed, retrying, errors };
        }
    }

    /// <summary>
    /// Reads the assets from D365 (major type / classification, priority, expected delivery date, responsible
    /// employee code), which the old D365 → LoqaHR asset push cannot carry. Seeded as "erp-assets-sync" (daily).
    /// </summary>
    [JobName("erp.assets-sync")]
    public class ErpAssetSyncPayload
    {
        public int? TenantId { get; set; }
    }

    public class ErpAssetSyncJob : IJobHandler<ErpAssetSyncPayload>
    {
        private readonly AppDbContext _db;
        private readonly IServiceProvider _services;

        public ErpAssetSyncJob(AppDbContext db, IServiceProvider services)
        {
            _db = db;
            _services = services;
        }

        public async Task HandleAsync(ErpAssetSyncPayload payload, JobContext context, CancellationToken ct)
        {
            var tenants = await _db.AssetModel.IgnoreQueryFilters()
                .Where(x => payload.TenantId == null || x.TenantId == payload.TenantId)
                .Select(x => x.TenantId).Distinct().ToListAsync(ct);

            var results = new List<object>();
            foreach (var tenant in tenants)
            {
                if (ct.IsCancellationRequested) break;
                try
                {
                    await TenantScope.RunAsync(_services, tenant, async sp =>
                    {
                        var r = await sp.GetRequiredService<IAssetService>().SyncFromErp();
                        results.Add(new { tenant, r.IsSuccess, r.Message });
                    });
                }
                catch (Exception ex)
                {
                    results.Add(new { tenant, IsSuccess = false, ex.Message });
                }
            }
            context.Result = results;
        }
    }
}
