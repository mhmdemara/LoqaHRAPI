using System.Globalization;
using LoqaHR.Access.Models.BackgroundJobs;

namespace LoqaHR.Services.BackgroundJobs.Core
{
    /// <summary>When a recurring job runs next: every N minutes, or daily at HH:mm (UTC).</summary>
    public static class RecurringSchedule
    {
        public static DateTime ComputeNextRun(RecurringJob rec, DateTime fromUtc)
        {
            if (rec.DailyAtUtc.HasValue)
            {
                var today = fromUtc.Date.Add(rec.DailyAtUtc.Value);
                return today > fromUtc ? today : today.AddDays(1);
            }
            var minutes = Math.Max(1, rec.IntervalMinutes ?? 60);
            return fromUtc.AddMinutes(minutes);
        }

        public static TimeSpan? ParseDailyAt(string? value) =>
            !string.IsNullOrWhiteSpace(value) && TimeSpan.TryParseExact(value.Trim(), new[] { @"hh\:mm", @"h\:mm", @"hh\:mm\:ss" }, CultureInfo.InvariantCulture, out var t)
                ? t
                : null;
    }
}
