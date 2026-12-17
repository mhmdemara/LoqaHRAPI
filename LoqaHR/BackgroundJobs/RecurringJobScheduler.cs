using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using LoqaHR.Access.Models.BackgroundJobs;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using LoqaHR.Access.DbContext;

namespace LoqaHRAPI.BackgroundJobs
{
    /// <summary>
    /// 1) بيحول المهام المتكررة (RecurringJobs) لمهام عادية في ميعادها.
    /// 2) بينضف المهام القديمة من الجدول.
    /// آمن مع أكتر من Instance: تحديث NextRunAt بشرط القيمة القديمة، فـ Instance واحدة بس اللي بتكسب.
    /// </summary>
    public sealed class RecurringJobScheduler : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly BackgroundJobsOptions _options;
        private readonly ILogger<RecurringJobScheduler> _logger;
        private DateTime _lastCleanup = DateTime.MinValue;

        public RecurringJobScheduler(IServiceScopeFactory scopeFactory, IOptions<BackgroundJobsOptions> options, ILogger<RecurringJobScheduler> logger)
        {
            _scopeFactory = scopeFactory;
            _options = options.Value;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (!_options.Enabled) return;

            try { await SeedAsync(stoppingToken); }
            catch (Exception ex) { _logger.LogError(ex, "Failed to seed recurring jobs."); }

            var interval = TimeSpan.FromSeconds(Math.Max(5, _options.SchedulerIntervalSeconds));
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await TickAsync(stoppingToken);
                    if (DateTime.UtcNow - _lastCleanup > TimeSpan.FromHours(1))
                    {
                        await CleanupAsync(stoppingToken);
                        _lastCleanup = DateTime.UtcNow;
                    }
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex) { _logger.LogError(ex, "Recurring job scheduler tick failed."); }

                try { await Task.Delay(interval, stoppingToken); } catch (OperationCanceledException) { break; }
            }
        }

        private async Task TickAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbcontext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var queue = scope.ServiceProvider.GetRequiredService<IBackgroundJobQueue>();
            var now = DateTime.UtcNow;

            var due = await dbcontext.RecurringJobs.AsNoTracking()
                .Where(r => r.IsActive && r.NextRunAt <= now)
                .ToListAsync(ct);

            foreach (var rec in due)
            {
                var previous = rec.NextRunAt;
                var next = ComputeNextRun(rec, now);

                // حجز الدورة دي (Instance واحدة بس اللي هتنجح)
                var won = await dbcontext.RecurringJobs
                    .Where(r => r.ID == rec.ID && r.NextRunAt == previous)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(r => r.NextRunAt, next)
                        .SetProperty(r => r.LastRunAt, now), ct);
                if (won == 0) continue;

                try
                {
                    var jobId = await queue.EnqueueRawAsync(rec.JobType, rec.Payload, new JobOptions
                    {
                        Queue = rec.Queue,
                        IdempotencyKey = $"recurring:{rec.ID}:{previous:yyyyMMddHHmm}",
                        CorrelationId = $"recurring:{rec.Name}",
                    }, ct);

                    await dbcontext.RecurringJobs.Where(r => r.ID == rec.ID)
                        .ExecuteUpdateAsync(s => s.SetProperty(r => r.LastJobId, (Guid?)jobId), ct);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to enqueue recurring job {Name} ({JobType}).", rec.Name, rec.JobType);
                }
            }
        }

        public static DateTime ComputeNextRun(RecurringJob rec, DateTime fromUtc) => RecurringSchedule.ComputeNextRun(rec, fromUtc);

        public static TimeSpan? ParseDailyAt(string? value) => RecurringSchedule.ParseDailyAt(value);

        /// <summary>
        /// Jobs the app needs even when appsettings has no "BackgroundJobs:RecurringJobs" section.
        /// A seed in appsettings with the same JobType replaces the default.
        /// </summary>
        public static readonly RecurringJobSeed[] DefaultSeeds =
        {
            // approvers with requests waiting more than the company setting Workflow.ReminderAfterHours (24): one reminder a day
            new RecurringJobSeed
            {
                Name = "workflow-reminders",
                JobType = "workflow.pending-reminders",
                Queue = "notifications",
                DailyAtUtc = "06:00",   // 09:00 Riyadh
                Payload = "{}",
            },
            // approval steps past their time limit: escalate to the approver's manager / flag
            new RecurringJobSeed
            {
                Name = "workflow-sla",
                JobType = "workflow.sla-escalation",
                Queue = "notifications",
                IntervalMinutes = 30,
                Payload = "{}",
            },
            // shift rotations: keep the schedules generated ahead
            new RecurringJobSeed
            {
                Name = "shift-rotations",
                JobType = "attendance.rotation-extend",
                Queue = "default",
                DailyAtUtc = "00:30",   // 03:30 Riyadh
                Payload = "{}",
            },
            // documents / contracts / probations about to end: employee, manager and one HR e-mail
            new RecurringJobSeed
            {
                Name = "employee-expiry-alerts",
                JobType = "employee.expiry-alerts",
                Queue = "notifications",
                DailyAtUtc = "05:00",   // 08:00 Riyadh
                Payload = "{}",
            },
            // approved promotions / terminations / rehires whose effective date has come
            new RecurringJobSeed
            {
                Name = "employee-actions",
                JobType = "employee.apply-actions",
                Queue = "default",
                DailyAtUtc = "21:05",   // 00:05 Riyadh
                Payload = "{}",
            },
            // D365: send approved leaves, loans, resignations (EOS), bank installations, clearances, business trips
            // and asset changes; failed sends are retried with a growing delay
            new RecurringJobSeed
            {
                Name = "erp-outbox",
                JobType = "erp.outbox-push",
                Queue = "heavy",
                IntervalMinutes = 10,
                Payload = "{}",
            },
            // D365: asset classification / priority / expected delivery / responsible employee
            new RecurringJobSeed
            {
                Name = "erp-assets-sync",
                JobType = "erp.assets-sync",
                Queue = "heavy",
                DailyAtUtc = "22:15",   // 01:15 Riyadh
                Payload = "{}",
            },
            // policies not acknowledged yet: remind the employees every few days
            new RecurringJobSeed
            {
                Name = "er-policy-reminders",
                JobType = "employee-relations.policy-reminders",
                Queue = "notifications",
                DailyAtUtc = "06:30",   // 09:30 Riyadh
                Payload = "{}",
            },
            // the daily attendance e-mail to the managers: each company at its own time (company settings, attendance)
            new RecurringJobSeed
            {
                Name = "attendance-daily-email",
                JobType = "attendance.daily-manager-email",
                Queue = "notifications",
                IntervalMinutes = 15,
                Payload = "{}",
            },
            // failures nobody would see: ERP outbox rows D365 refused (company admins), dead jobs (superadmins)
            new RecurringJobSeed
            {
                Name = "ops-failure-alerts",
                JobType = "ops.failure-alerts",
                Queue = "notifications",
                IntervalMinutes = 60,
                Payload = "{}",
            },
        };

        private async Task SeedAsync(CancellationToken ct)
        {
            var seeds = _options.RecurringJobs
                .Concat(DefaultSeeds.Where(d => !_options.RecurringJobs.Any(s => string.Equals(s.JobType, d.JobType, StringComparison.OrdinalIgnoreCase))))
                .ToList();
            if (seeds.Count == 0) return;
            using var scope = _scopeFactory.CreateScope();
            var dbcontext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var registry = scope.ServiceProvider.GetRequiredService<JobRegistry>();

            var existing = await dbcontext.RecurringJobs.Select(r => new { r.Name, r.JobType }).ToListAsync(ct);
            // a default is skipped when any recurring job of the same type exists (an admin may have added it by hand)
            foreach (var seed in seeds.Where(s => !existing.Any(e => e.Name == s.Name)
                                                  && (_options.RecurringJobs.Contains(s) || !existing.Any(e => e.JobType == s.JobType))))
            {
                if (!registry.IsRegistered(seed.JobType))
                {
                    _logger.LogWarning("Recurring job {Name} skipped: job type {JobType} is not registered.", seed.Name, seed.JobType);
                    continue;
                }
                var rec = new RecurringJob
                {
                    Name = seed.Name,
                    JobType = seed.JobType,
                    Payload = string.IsNullOrWhiteSpace(seed.Payload) ? "{}" : seed.Payload,
                    Queue = string.IsNullOrWhiteSpace(seed.Queue) ? null : seed.Queue.Trim().ToLowerInvariant(),
                    IntervalMinutes = seed.IntervalMinutes,
                    DailyAtUtc = ParseDailyAt(seed.DailyAtUtc),
                    IsActive = true,
                };
                rec.NextRunAt = ComputeNextRun(rec, DateTime.UtcNow);
                dbcontext.RecurringJobs.Add(rec);
            }
            await dbcontext.SaveChangesAsync(ct);
        }

        private async Task CleanupAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbcontext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var okBefore = DateTime.UtcNow.AddDays(-Math.Max(1, _options.SucceededRetentionDays));
            var deadBefore = DateTime.UtcNow.AddDays(-Math.Max(1, _options.DeadLetterRetentionDays));

            var removed = await dbcontext.BackgroundJobs
                .Where(j => ((j.Status == BackgroundJobStatus.Succeeded || j.Status == BackgroundJobStatus.Cancelled) && j.CompletedAt < okBefore)
                         || (j.Status == BackgroundJobStatus.DeadLetter && j.CompletedAt < deadBefore))
                .ExecuteDeleteAsync(ct);

            if (removed > 0) _logger.LogInformation("Background jobs cleanup removed {Count} old job(s).", removed);
        }
    }
}
