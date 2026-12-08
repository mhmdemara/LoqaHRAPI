using System.Globalization;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Attendance
{
    /// <summary>Parsing and shared checks of the time & attendance requests.</summary>
    public static class TimeRequestHelpers
    {
        private static readonly string[] DateFormats = { "yyyy-MM-dd", "dd/MM/yyyy", "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ss.fffZ" };
        private static readonly string[] TimeFormats = { @"hh\:mm", @"h\:mm", @"hh\:mm\:ss" };

        public static DateTime? ParseDate(string? value) =>
            !string.IsNullOrWhiteSpace(value) && DateTime.TryParseExact(value.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                ? d.Date
                : null;

        public static TimeSpan? ParseTime(string? value) =>
            !string.IsNullOrWhiteSpace(value) && TimeSpan.TryParseExact(value.Trim(), TimeFormats, CultureInfo.InvariantCulture, out var t)
            && t >= TimeSpan.Zero && t < TimeSpan.FromDays(1)
                ? t
                : null;

        public static string Hm(TimeSpan? t) => t.HasValue ? t.Value.ToString(@"hh\:mm") : "";

        public static string Duration(int minutes) => $"{minutes / 60}:{minutes % 60:00}";

        /// <summary>Error text when the month of <paramref name="day"/> is approved for this employee (nothing can change it).</summary>
        public static async Task<string?> MonthLockedAsync(AppDbContext db, int userId, DateTime day)
        {
            var locked = await db.TimesheetPeriods.AnyAsync(p =>
                p.UserId == userId && p.Year == day.Year && p.Month == day.Month && p.Status == RequestStatus.Approved);
            return locked ? $"The timesheet of {day:yyyy-MM} is already approved. Ask HR to reopen it first." : null;
        }

        /// <summary>Config int with a default (e.g. Attendance:CorrectionMaxDays).</summary>
        public static int ConfigInt(Microsoft.Extensions.Configuration.IConfiguration config, string key, int fallback) =>
            int.TryParse(config[key], out var v) && v > 0 ? v : fallback;
    }
}
