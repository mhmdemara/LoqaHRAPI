using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using LoqaHR.Services.BackgroundJobs.Handlers;
using LoqaHR.Services.Workflow;
using Microsoft.EntityFrameworkCore;
using LoqaHR.Services.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace LoqaHR.Services.BackgroundJobs.Jobs
{
    /// <summary>
    /// Daily reminder: every approver who has steps waiting longer than <see cref="AfterHours"/> gets ONE
    /// push + ONE e-mail with the count (not one per request). Runs company by company.
    /// Seeded as the recurring job "workflow-reminders" (daily 06:00 UTC = 09:00 Riyadh).
    /// </summary>
    [JobName("workflow.pending-reminders")]
    public class WorkflowReminderPayload
    {
        /// <summary>Only steps waiting at least this long. 0 = each company's Workflow.ReminderAfterHours setting (default 24).</summary>
        public int AfterHours { get; set; }

        public bool SendEmail { get; set; } = true;
        public bool SendPush { get; set; } = true;
    }

    public class WorkflowReminderJob : IJobHandler<WorkflowReminderPayload>
    {
        private readonly AppDbContext _db;
        private readonly IServiceProvider _services;
        private readonly IBackgroundJobQueue _jobs;
        private readonly ITenantSettings _settings;

        public WorkflowReminderJob(AppDbContext db, IServiceProvider services, IBackgroundJobQueue jobs, ITenantSettings settings)
        {
            _db = db;
            _services = services;
            _jobs = jobs;
            _settings = settings;
        }

        public async Task HandleAsync(WorkflowReminderPayload payload, JobContext context, CancellationToken ct)
        {
            // each company sets its own delay (Workflow.ReminderAfterHours, at least 1 hour); a payload value overrides it
            var now = DateTime.UtcNow;
            var before = now.AddHours(-(payload.AfterHours > 0 ? payload.AfterHours : 1));

            // every company at once: the job has no request, so the company filter is switched off here
            var waiting = await _db.WorkflowStepInstances.IgnoreQueryFilters()
                .Where(s => s.Status == WorkflowState.PendingApproval && s.CreatedAt <= before)
                .Select(s => new
                {
                    s.TenantId,
                    s.AssignedToUserId,
                    s.AssignedRole,
                    s.CreatedAt,
                    Target = s.WorkflowInstance.TargetEntity,
                    InstanceStatus = s.WorkflowInstance.Status,
                })
                .Where(s => s.InstanceStatus == WorkflowState.PendingApproval || s.InstanceStatus == WorkflowState.Submitted)
                .ToListAsync(ct);

            var reminded = 0;
            var counted = 0;
            foreach (var all in waiting.GroupBy(s => s.TenantId))
            {
                var hours = payload.AfterHours > 0
                    ? payload.AfterHours
                    : (await _settings.ForAsync(all.Key)).Int(TenantSettingsCatalog.Keys.ReminderAfterHours);
                var limit = now.AddHours(-hours);
                var company = all.Where(s => s.CreatedAt <= limit).GroupBy(s => s.TenantId).FirstOrDefault();
                if (company == null) continue;
                counted += company.Count();
                var webUrl = (await _settings.ForAsync(all.Key)).OptionalString(TenantSettingsCatalog.Keys.WebUrl);
                // approver -> (count, oldest)
                var perUser = new Dictionary<int, (int Count, DateTime Oldest)>();
                void Add(int userId, DateTime created)
                {
                    perUser[userId] = perUser.TryGetValue(userId, out var v)
                        ? (v.Count + 1, created < v.Oldest ? created : v.Oldest)
                        : (1, created);
                }

                await TenantScope.RunAsync(_services, company.Key, async sp =>
                {
                    var db = sp.GetRequiredService<AppDbContext>();
                    foreach (var step in company)
                    {
                        if (step.AssignedToUserId.HasValue)
                        {
                            Add(step.AssignedToUserId.Value, step.CreatedAt);
                            foreach (var d in await WorkflowAccess.DelegatesOfAsync(db, step.AssignedToUserId.Value, step.Target, DateTime.Today))
                                Add(d, step.CreatedAt);
                        }
                        else if (!string.IsNullOrWhiteSpace(step.AssignedRole))
                        {
                            var role = step.AssignedRole;
                            var roleUsers = await (from ur in db.UserRoles
                                                   join r in db.Roles on ur.RoleId equals r.Id
                                                   join u in db.Users on ur.UserId equals u.Id
                                                   where r.Name == role && u.Status == UserStatus.Active && u.TenantId == company.Key
                                                   select u.Id).Distinct().ToListAsync(ct);
                            foreach (var u in roleUsers) Add(u, step.CreatedAt);
                        }
                    }

                    if (perUser.Count == 0) return;
                    var ids = perUser.Keys.ToList();
                    var people = await db.Users.Where(u => ids.Contains(u.Id) && u.Status == UserStatus.Active)
                        .Select(u => new { u.Id, u.Email, u.FirstName })
                        .ToListAsync(ct);

                    var push = sp.GetRequiredService<IPushNotification>();
                    foreach (var p in people)
                    {
                        var (count, oldest) = perUser[p.Id];
                        var days = Math.Max(1, (int)Math.Floor((now - oldest).TotalDays));
                        if (payload.SendPush)
                        {
                            await push.SendPushToUser(p.Id,
                                $"لديك {count} طلب/طلبات بانتظار موافقتك | {count} request(s) waiting for your approval",
                                "Workflow Approval", NotiTypeEnum.Workflow);
                        }
                        if (payload.SendEmail && !string.IsNullOrWhiteSpace(p.Email))
                        {
                            await _jobs.EnqueueAsync(new EmailPayload
                            {
                                To = new List<string> { p.Email! },
                                Subject = $"تذكير: {count} طلب بانتظار موافقتك | Reminder: {count} pending approval(s)",
                                Content = WorkflowEmailTemplates.PendingReminder(p.FirstName, count, days, webUrl),
                            }, new JobOptions { IdempotencyKey = $"wf-reminder:{p.Id}:{now:yyyyMMdd}" }, ct);
                        }
                        reminded++;
                    }
                });
            }

            context.Result = new { waitingSteps = counted, remindedUsers = reminded, afterHours = payload.AfterHours > 0 ? payload.AfterHours : (int?)null };
        }
    }
}
