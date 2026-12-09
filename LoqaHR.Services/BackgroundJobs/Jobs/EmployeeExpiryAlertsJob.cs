using System.Net;
using System.Text;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using LoqaHR.Services.BackgroundJobs.Handlers;
using Microsoft.EntityFrameworkCore;
using LoqaHR.Services.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace LoqaHR.Services.BackgroundJobs.Jobs
{
    /// <summary>
    /// Daily, company by company:
    ///  - documents expiring within their type's AlertDaysBefore, and documents just expired: push to the employee;
    ///  - active contracts ending within the company setting Employee.ContractAlertDays (60): push to the manager;
    ///  - probations ending within Employee.ProbationAlertDays (14) and not evaluated: push to the manager;
    /// and ONE e-mail to HR (hr / admin roles) listing everything new of the day.
    /// Each item alerts once per date (a renewed document or extended probation alerts again).
    /// Seeded as the recurring job "employee-expiry-alerts".
    /// </summary>
    [JobName("employee.expiry-alerts")]
    public class EmployeeExpiryAlertsPayload
    {
        public bool SendEmail { get; set; } = true;
        public bool SendPush { get; set; } = true;
    }

    public class EmployeeExpiryAlertsJob : IJobHandler<EmployeeExpiryAlertsPayload>
    {
        private readonly AppDbContext _db;
        private readonly IServiceProvider _services;
        private readonly IBackgroundJobQueue _jobs;
        private readonly ITenantSettings _settings;

        public EmployeeExpiryAlertsJob(AppDbContext db, IServiceProvider services, IBackgroundJobQueue jobs, ITenantSettings settings)
        {
            _db = db;
            _services = services;
            _jobs = jobs;
            _settings = settings;
        }

        public async Task HandleAsync(EmployeeExpiryAlertsPayload payload, JobContext context, CancellationToken ct)
        {
            var tenants = (await _db.EmployeeDocuments.IgnoreQueryFilters().Where(d => d.ExpiryDate != null).Select(d => d.TenantId).Distinct().ToListAsync(ct))
                .Concat(await _db.EmployeeContracts.IgnoreQueryFilters().Where(c => c.Status == ContractStatus.Active && c.EndDate != null).Select(c => c.TenantId).Distinct().ToListAsync(ct))
                .Concat(await _db.Probations.IgnoreQueryFilters().Where(p => p.Status == ProbationStatus.InProgress).Select(p => p.TenantId).Distinct().ToListAsync(ct))
                .Distinct().ToList();

            int docs = 0, contracts = 0, probations = 0;
            foreach (var tenant in tenants)
            {
                await TenantScope.RunAsync(_services, tenant, async sp =>
                {
                    var (d, c, p) = await RunCompanyAsync(sp, tenant, payload, ct);
                    docs += d; contracts += c; probations += p;
                });
            }
            context.Result = new { companies = tenants.Count, documents = docs, contracts, probations };
        }

        private async Task<(int, int, int)> RunCompanyAsync(IServiceProvider sp, int tenant, EmployeeExpiryAlertsPayload payload, CancellationToken ct)
        {
            var db = sp.GetRequiredService<AppDbContext>();
            var push = sp.GetRequiredService<IPushNotification>();
            var today = DateTime.Now.Date;
            var settings = await _settings.ForAsync(tenant);
            var contractDays = settings.Int(TenantSettingsCatalog.Keys.ContractAlertDays);
            var probationDays = settings.Int(TenantSettingsCatalog.Keys.ProbationAlertDays);
            var notices = new List<(int UserId, string Message)>();
            var lines = new List<(string Section, string Who, string What, DateTime When)>();

            var people = await db.Users.AsNoTracking()
                .Select(u => new { u.Id, Name = u.FirstName + " " + u.LastName, u.UniqueId, u.ParentId, u.Status })
                .ToDictionaryAsync(u => u.Id, ct);
            string Who(int id) => people.TryGetValue(id, out var p) ? $"{p.Name.Trim()} ({p.UniqueId})" : $"#{id}";

            // ---------------------------------------------------------- documents
            var docs = await db.EmployeeDocuments.Include(d => d.DocumentType)
                .Where(d => d.ExpiryDate != null && d.ExpiryDate <= today.AddDays(d.DocumentType!.AlertDaysBefore)
                            && ((d.ExpiryDate >= today && d.ExpiryAlertSentFor != d.ExpiryDate) || (d.ExpiryDate < today && !d.ExpiredAlertSent)))
                .ToListAsync(ct);
            foreach (var d in docs.Where(d => people.TryGetValue(d.UserId, out var p) && p.Status == UserStatus.Active))
            {
                var type = d.DocumentType?.Name ?? "Document";
                var expired = d.ExpiryDate < today;
                if (expired) d.ExpiredAlertSent = true;
                d.ExpiryAlertSentFor = d.ExpiryDate;
                notices.Add((d.UserId, expired
                    ? $"انتهت صلاحية {type} بتاريخ {d.ExpiryDate:yyyy-MM-dd} | Your {type} expired on {d.ExpiryDate:yyyy-MM-dd}"
                    : $"تنتهي صلاحية {type} بتاريخ {d.ExpiryDate:yyyy-MM-dd} | Your {type} expires on {d.ExpiryDate:yyyy-MM-dd}"));
                lines.Add((expired ? "Expired documents" : "Documents expiring soon", Who(d.UserId), type + (d.Number != null ? $" {d.Number}" : ""), d.ExpiryDate!.Value));
            }

            // ---------------------------------------------------------- contracts
            var contracts = await db.EmployeeContracts
                .Where(c => c.Status == ContractStatus.Active && c.EndDate != null && c.EndDate <= today.AddDays(contractDays)
                            && c.EndAlertSentFor != c.EndDate)
                .ToListAsync(ct);
            foreach (var c in contracts)
            {
                c.EndAlertSentFor = c.EndDate;
                if (people.TryGetValue(c.UserId, out var p) && p.ParentId.HasValue)
                    notices.Add((p.ParentId.Value, $"عقد {p.Name.Trim()} ينتهي بتاريخ {c.EndDate:yyyy-MM-dd} | {p.Name.Trim()}'s contract ends on {c.EndDate:yyyy-MM-dd}"));
                lines.Add(("Contracts ending", Who(c.UserId), c.ContractNumber, c.EndDate!.Value));
            }

            // ---------------------------------------------------------- probations
            var probations = await db.Probations
                .Where(p => p.Status == ProbationStatus.InProgress && p.EndDate <= today.AddDays(probationDays) && p.ReminderSentFor != p.EndDate)
                .ToListAsync(ct);
            foreach (var pr in probations)
            {
                pr.ReminderSentFor = pr.EndDate;
                if (people.TryGetValue(pr.UserId, out var p) && p.ParentId.HasValue)
                    notices.Add((p.ParentId.Value, $"فترة تجربة {p.Name.Trim()} تنتهي {pr.EndDate:yyyy-MM-dd}: يرجى التقييم | {p.Name.Trim()}'s probation ends on {pr.EndDate:yyyy-MM-dd}: please evaluate"));
                lines.Add(("Probations to evaluate", Who(pr.UserId), "", pr.EndDate));
            }

            await db.SaveChangesAsync(ct);

            if (payload.SendPush)
            {
                foreach (var (userId, message) in notices)
                {
                    try { await push.SendPushToUser(userId, message, "HR", NotiTypeEnum.Workflow); }
                    catch { /* one failed push must not stop the others */ }
                }
            }

            if (payload.SendEmail && lines.Count > 0)
            {
                var hr = await (from ur in db.UserRoles
                                join r in db.Roles on ur.RoleId equals r.Id
                                join u in db.Users on ur.UserId equals u.Id
                                where (r.Name == "hr" || r.Name == "admin") && u.Status == UserStatus.Active && u.TenantId == tenant && u.Email != null
                                select u.Email!).Distinct().ToListAsync(ct);
                if (hr.Count > 0)
                {
                    await _jobs.EnqueueAsync(new EmailPayload
                    {
                        To = hr,
                        Subject = $"تنبيهات الموظفين | Employee alerts ({lines.Count}) {today:yyyy-MM-dd}",
                        Content = Html(lines, settings.OptionalString(TenantSettingsCatalog.Keys.WebUrl)),
                    }, new JobOptions { IdempotencyKey = $"employee-alerts:{tenant}:{today:yyyyMMdd}" }, ct);
                }
            }
            return (docs.Count, contracts.Count, probations.Count);
        }

        private static string Html(List<(string Section, string Who, string What, DateTime When)> lines, string? webUrl)
        {
            var sb = new StringBuilder();
            sb.Append("<div style=\"font-family:Arial,sans-serif;font-size:14px\">");
            sb.Append("<p>تنبيهات اليوم من LoqaHR | Today's alerts from LoqaHR</p>");
            foreach (var g in lines.GroupBy(l => l.Section))
            {
                sb.Append($"<h3 style=\"margin:16px 0 6px\">{WebUtility.HtmlEncode(g.Key)} ({g.Count()})</h3>");
                sb.Append("<table cellpadding=\"6\" style=\"border-collapse:collapse;border:1px solid #ddd\">");
                foreach (var l in g.OrderBy(x => x.When))
                    sb.Append($"<tr><td style=\"border:1px solid #ddd\">{WebUtility.HtmlEncode(l.Who)}</td><td style=\"border:1px solid #ddd\">{WebUtility.HtmlEncode(l.What)}</td><td style=\"border:1px solid #ddd\">{l.When:yyyy-MM-dd}</td></tr>");
                sb.Append("</table>");
            }
            if (!string.IsNullOrWhiteSpace(webUrl))
                sb.Append($"<p><a href=\"{WebUtility.HtmlEncode(webUrl)}\">LoqaHR</a></p>");
            sb.Append("</div>");
            return sb.ToString();
        }
    }
}
