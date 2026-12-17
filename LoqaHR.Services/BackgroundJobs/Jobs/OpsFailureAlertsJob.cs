using System.Net;
using System.Text;
using LoqaHR.Access;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.BackgroundJobs;
using LoqaHR.Access.Models.Integration;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using LoqaHR.Services.EmailSender;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.BackgroundJobs.Jobs
{
    /// <summary>
    /// Hourly: tells people about failures nobody would otherwise see.
    /// - ERP outbox rows that failed (D365 refused them or every retry failed): e-mail to the company's admins,
    ///   once per row (the company's last alert time is kept in ApplicationSettings "Ops.LastFailureAlertAt").
    /// - Background jobs that ended in DeadLetter during the last hour: e-mail to the platform's superadmins.
    /// Seeded as the recurring job "ops-failure-alerts".
    /// </summary>
    [JobName("ops.failure-alerts")]
    public class OpsFailureAlertsPayload
    {
    }

    public class OpsFailureAlertsJob : IJobHandler<OpsFailureAlertsPayload>
    {
        public const string MarkerKey = "Ops.LastFailureAlertAt";
        private const int MaxListed = 50;

        private readonly AppDbContext _db;
        private readonly IServiceProvider _services;
        private readonly ILogger<OpsFailureAlertsJob>? _log;

        public OpsFailureAlertsJob(AppDbContext db, IServiceProvider services, ILogger<OpsFailureAlertsJob>? log = null)
        {
            _db = db;
            _services = services;
            _log = log;
        }

        public async Task HandleAsync(OpsFailureAlertsPayload payload, JobContext context, CancellationToken ct)
        {
            var now = DateTime.UtcNow;
            int outboxAlerts = 0, jobAlerts = 0;

            // ---- ERP outbox, company by company
            var tenants = await _db.ErpOutbox.IgnoreQueryFilters()
                .Where(o => o.Status == ErpOutboxStatus.Failed && o.UpdatedAt > now.AddDays(-7))
                .Select(o => o.TenantId).Distinct().ToListAsync(ct);
            foreach (var tenant in tenants)
            {
                await TenantScope.RunAsync(_services, tenant, async sp =>
                {
                    if (await AlertOutboxAsync(sp, tenant, now, ct)) outboxAlerts++;
                });
            }

            // ---- background jobs that gave up during the last hour
            var dead = await _db.BackgroundJobs.AsNoTracking()
                .Where(j => j.Status == BackgroundJobStatus.DeadLetter && j.CompletedAt > now.AddHours(-1) && j.JobType != "ops.failure-alerts")
                .OrderByDescending(j => j.CompletedAt)
                .Select(j => new { j.JobType, j.CompletedAt, j.Attempts, j.LastError })
                .Take(MaxListed + 1).ToListAsync(ct);
            if (dead.Count > 0)
            {
                var admins = await (from ur in _db.UserRoles
                                    join r in _db.Roles on ur.RoleId equals r.Id
                                    join u in _db.Users.IgnoreQueryFilters() on ur.UserId equals u.Id
                                    where r.Name == UserRoles.SuperAdmin && u.Status == UserStatus.Active && u.Email != null && u.Email != ""
                                    select new { u.Email, u.TenantId }).ToListAsync(ct);
                var body = new StringBuilder("<p>These background jobs failed every retry during the last hour. Retry them from System → Background jobs.</p><table border=\"1\" cellpadding=\"4\"><tr><th>Job</th><th>Failed at (UTC)</th><th>Attempts</th><th>Error</th></tr>");
                foreach (var j in dead.Take(MaxListed))
                    body.Append($"<tr><td>{H(j.JobType)}</td><td>{j.CompletedAt:yyyy-MM-dd HH:mm}</td><td>{j.Attempts}</td><td>{H(Cut(j.LastError))}</td></tr>");
                body.Append("</table>");
                if (dead.Count > MaxListed) body.Append($"<p>…and more.</p>");
                foreach (var group in admins.GroupBy(a => a.TenantId ?? 0))
                {
                    await TenantScope.RunAsync(_services, group.Key, async sp =>
                    {
                        var to = string.Join(",", group.Select(a => a.Email).Distinct());
                        await Send(sp, to, $"LoqaHR: {Math.Min(dead.Count, MaxListed)} background job(s) failed", body.ToString());
                        jobAlerts++;
                    });
                }
            }

            context.Result = new { outboxAlerts, jobAlerts, deadJobs = dead.Count };
        }

        /// <summary>Failed outbox rows since the company's last alert, to its admins. True when an e-mail went out.</summary>
        private async Task<bool> AlertOutboxAsync(IServiceProvider sp, int tenant, DateTime now, CancellationToken ct)
        {
            var db = sp.GetRequiredService<AppDbContext>();
            var marker = await db.ApplicationSettings.FirstOrDefaultAsync(s => s.Key == MarkerKey, ct);
            var since = DateTime.TryParse(marker?.Value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var m) ? m : now.AddDays(-1);

            var failed = await db.ErpOutbox.AsNoTracking()
                .Where(o => o.Status == ErpOutboxStatus.Failed && o.UpdatedAt > since && o.UpdatedAt <= now)
                .OrderByDescending(o => o.UpdatedAt)
                .Select(o => new { o.TargetEntity, o.EntityId, o.Attempts, o.LastError, o.UpdatedAt })
                .Take(MaxListed + 1).ToListAsync(ct);

            if (marker == null) db.ApplicationSettings.Add(new ApplicationSetting { Key = MarkerKey, Value = now.ToString("O"), TenantId = tenant });
            else marker.Value = now.ToString("O");
            await db.SaveChangesAsync(ct);
            if (failed.Count == 0) return false;

            var admins = await (from ur in db.UserRoles
                                join r in db.Roles on ur.RoleId equals r.Id
                                join u in db.Users on ur.UserId equals u.Id
                                where r.Name == UserRoles.Admin && u.Status == UserStatus.Active && u.Email != null && u.Email != ""
                                select u.Email).Distinct().ToListAsync(ct);
            if (admins.Count == 0) return false;

            var body = new StringBuilder("<p>D365 did not accept these records. Fix the data if needed, then resend them from Integration → ERP outbox.</p><table border=\"1\" cellpadding=\"4\"><tr><th>Type</th><th>Record</th><th>Attempts</th><th>Error</th></tr>");
            foreach (var f in failed.Take(MaxListed))
                body.Append($"<tr><td>{H(f.TargetEntity)}</td><td>{f.EntityId}</td><td>{f.Attempts}</td><td>{H(Cut(f.LastError))}</td></tr>");
            body.Append("</table>");
            if (failed.Count > MaxListed) body.Append("<p>…and more: see the ERP outbox screen.</p>");
            await Send(sp, string.Join(",", admins), $"LoqaHR: {Math.Min(failed.Count, MaxListed)} record(s) not sent to D365", body.ToString());
            return true;
        }

        private async Task Send(IServiceProvider sp, string to, string subject, string html)
        {
            try
            {
                await sp.GetRequiredService<IAppEmailSender>().SendEmailAsync(to, subject, html);
            }
            catch (Exception ex)
            {
                _log?.LogError(ex, "Failure alert e-mail to {To}", to);
            }
        }

        private static string H(string? v) => WebUtility.HtmlEncode(v ?? "");
        private static string Cut(string? v) => v == null ? "" : v.Length > 300 ? v[..300] + "…" : v;
    }
}
