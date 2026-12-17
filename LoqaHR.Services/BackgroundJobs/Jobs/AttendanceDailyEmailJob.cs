using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Services.Attendance;
using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.BackgroundJobs.Core;
using LoqaHR.Services.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoqaHR.Services.BackgroundJobs.Jobs
{
    /// <summary>
    /// The daily attendance e-mail to the managers: yesterday's check-in / check-out of their team (HTML table + Excel).
    /// Runs every 15 minutes; each company is sent once a day, at the time it sets in its settings
    /// (Attendance.DailyEmailTime, in the company's time zone), when Attendance.DailyEmailEnabled is on.
    /// Attendance.DailyEmailScope: Direct (direct reports) or AllLevels (everyone under the manager).
    /// The company-wide report goes, at the same time, to Attendance.HrDailyEmailRecipients when set.
    /// Seeded as the recurring job "attendance-daily-email". "Run now" (Force) sends to every company at once.
    /// </summary>
    [JobName("attendance.daily-manager-email")]
    public class AttendanceDailyEmailPayload
    {
        /// <summary>Send now, whatever the time and even if it was already sent today.</summary>
        public bool Force { get; set; }
    }

    public class AttendanceDailyEmailJob : IJobHandler<AttendanceDailyEmailPayload>
    {
        /// <summary>The company's last sent day (yyyy-MM-dd, its own date): a plain row, not a setting of the screen.</summary>
        public const string LastSentKey = "Attendance.DailyEmailLastSent";

        private readonly AppDbContext _db;
        private readonly IServiceProvider _services;

        public AttendanceDailyEmailJob(AppDbContext db, IServiceProvider services)
        {
            _db = db;
            _services = services;
        }

        public async Task HandleAsync(AttendanceDailyEmailPayload payload, JobContext context, CancellationToken ct)
        {
            var tenants = await _db.Users.IgnoreQueryFilters()
                .Where(u => u.Status == UserStatus.Active && u.ParentId != null && u.TenantId != null)
                .Select(u => u.TenantId!.Value).Distinct().ToListAsync(ct);
            int companies = 0, emails = 0;
            foreach (var tenant in tenants)
            {
                await TenantScope.RunAsync(_services, tenant, async sp =>
                {
                    var sent = await RunCompanyAsync(sp, tenant, payload.Force, ct);
                    if (sent != null) { companies++; emails += sent.Value; }
                });
            }
            context.Result = new { companies, emails };
        }

        /// <summary>Null when it is not this company's time (or it was already sent today); else the e-mails sent.</summary>
        private static async Task<int?> RunCompanyAsync(IServiceProvider sp, int tenant, bool force, CancellationToken ct)
        {
            var settings = await sp.GetRequiredService<ITenantSettings>().ForAsync(tenant);
            if (!force && !settings.Bool(TenantSettingsCatalog.Keys.DailyEmailEnabled)) return null;

            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, settings.TimeZone());
            var at = TimeSpan.TryParse(settings.String(TenantSettingsCatalog.Keys.DailyEmailTime), out var t) ? t : new TimeSpan(8, 0, 0);
            if (!force && localNow.TimeOfDay < at) return null;

            var db = sp.GetRequiredService<AppDbContext>();
            var today = localNow.Date.ToString("yyyy-MM-dd");
            var mark = await db.ApplicationSettings.FirstOrDefaultAsync(s => s.Key == LastSentKey, ct);
            if (!force && mark?.Value == today) return null;

            // mark first, so an overlapping run can't send twice
            if (mark == null) db.ApplicationSettings.Add(new ApplicationSetting { Key = LastSentKey, Value = today, TenantId = tenant });
            else mark.Value = today;
            await db.SaveChangesAsync(ct);

            var directOnly = !string.Equals(settings.String(TenantSettingsCatalog.Keys.DailyEmailScope), "AllLevels", StringComparison.OrdinalIgnoreCase);
            var attendance = sp.GetRequiredService<IAttendanceValidator>();
            var yesterday = localNow.Date.AddDays(-1);
            var sent = await attendance.SendManagerDailyEmailsAsync(yesterday, directOnly);
            // the company-wide report to HR, when the company named who receives it
            if ((await attendance.HrRecipientsAsync()).Count > 0)
            {
                var hr = await attendance.AttendanceDailyReport(new LoqaHR.Dtos.ViewModels.AttendanceReportFilter { TransDate = yesterday });
                if (hr.IsSuccess) sent++;
            }
            return sent;
        }
    }
}
