using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Core.Services.PushNotification;
using LoqaHR.Dtos.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Performance
{
    /// <summary>Who is calling a performance endpoint: HR sees everyone, a manager his direct reports.</summary>
    public readonly record struct PerfCaller(int UserId, bool IsHr);

    /// <summary>Shared helpers of the performance module (access, names, notifications, dates).</summary>
    public class PerformanceCore
    {
        public const string Ok = "Done";
        private readonly AppDbContext _db;
        private readonly IPushNotification _push;

        public PerformanceCore(AppDbContext db, IPushNotification push)
        {
            _db = db;
            _push = push;
        }

        /// <summary>Direct reports of a manager.</summary>
        public IQueryable<int> TeamIds(int managerId) => _db.Users.Where(u => u.ParentId == managerId).Select(u => u.Id);

        public Task<int?> ManagerOfAsync(int userId) =>
            _db.Users.Where(u => u.Id == userId).Select(u => u.ParentId).FirstOrDefaultAsync();

        /// <summary>The employee himself, his direct manager or HR.</summary>
        public async Task<bool> CanSeeAsync(PerfCaller c, int userId) =>
            c.IsHr || c.UserId == userId || await IsManagerOfAsync(c.UserId, userId);

        /// <summary>His direct manager or HR (not the employee himself).</summary>
        public async Task<bool> CanManageAsync(PerfCaller c, int userId) =>
            c.IsHr || (c.UserId != userId && await IsManagerOfAsync(c.UserId, userId));

        public Task<bool> IsManagerOfAsync(int managerId, int userId) =>
            _db.Users.AnyAsync(u => u.Id == userId && u.ParentId == managerId);

        public async Task<Dictionary<int, PerfPersonDto>> PeopleAsync(IEnumerable<int?> ids)
        {
            var list = ids.Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToList();
            if (list.Count == 0) return new();
            return await _db.Users.IgnoreQueryFilters().Where(u => list.Contains(u.Id))
                .Select(u => new PerfPersonDto
                {
                    Id = u.Id,
                    Name = (u.FirstName + " " + (u.LastName ?? "")).Trim(),
                    Code = u.UniqueId,
                    JobName = u.JobName,
                    DepartmentCode = u.DepartmentCode,
                })
                .ToDictionaryAsync(u => u.Id);
        }

        /// <summary>Employees the caller manages (HR: active employees matching the search, first 50).</summary>
        public async Task<List<PerfPersonDto>> ScopeAsync(PerfCaller c, string? search)
        {
            var q = _db.Users.AsNoTracking().Where(u => u.Status == LoqaHR.Access.Enum.UserStatus.Active && u.Id != c.UserId);
            if (!c.IsHr) q = q.Where(u => u.ParentId == c.UserId);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                q = q.Where(u => (u.FirstName + " " + u.LastName).Contains(s) || u.UniqueId!.Contains(s));
            }
            return await q.OrderBy(u => u.FirstName).ThenBy(u => u.LastName).Take(c.IsHr ? 50 : 500)
                .Select(u => new PerfPersonDto
                {
                    Id = u.Id, Name = (u.FirstName + " " + (u.LastName ?? "")).Trim(), Code = u.UniqueId, JobName = u.JobName, DepartmentCode = u.DepartmentCode,
                })
                .ToListAsync();
        }

        public static PerfPersonDto Person(Dictionary<int, PerfPersonDto> people, int id) =>
            people.TryGetValue(id, out var p) ? p : new PerfPersonDto { Id = id, Name = "#" + id };

        public static string? Name(Dictionary<int, PerfPersonDto> people, int? id) =>
            id.HasValue && people.TryGetValue(id.Value, out var p) ? p.Name : null;

        /// <summary>Push (and in-app) notification; never fails the caller.</summary>
        public async Task NotifyAsync(int? userId, string ar, string en)
        {
            if (userId is not > 0) return;
            try { await _push.SendPushToUser(userId.Value, $"{ar} | {en}", "Performance", NotiTypeEnum.Workflow); }
            catch { /* notifications are best effort */ }
        }

        public static DateTime? Date(string? value) => LoqaHR.Services.Attendance.TimeRequestHelpers.ParseDate(value);

        public static string? Clean(string? value, int max)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var v = value.Trim();
            return v.Length > max ? v[..max] : v;
        }

        public static ResponseDTO Fail(List<string> errors) =>
            errors.Count == 1 ? ResponseDTO.Error(errors[0]) : ResponseDTO.ErrorData("Not valid", errors);
    }
}
