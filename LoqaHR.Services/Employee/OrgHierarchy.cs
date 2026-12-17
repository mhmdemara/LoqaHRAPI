using LoqaHR.Access.DbContext;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Employee
{
    /// <summary>The reporting line (AppUser.ParentId = direct manager).</summary>
    public static class OrgHierarchy
    {
        /// <summary>
        /// Everyone under the manager, at every level: his direct reports, their reports, and so on to the
        /// last level. Former employees are included (their history still belongs to the team). Safe against
        /// loops in the data (A manages B manages A). The manager himself is not included.
        /// </summary>
        public static async Task<HashSet<int>> SubordinateIdsAsync(AppDbContext db, int managerId)
        {
            var links = await db.Users.AsNoTracking()
                .Where(u => u.ParentId != null && u.ParentId != 0)
                .Select(u => new { u.Id, ParentId = u.ParentId!.Value })
                .ToListAsync();
            var children = links.GroupBy(l => l.ParentId).ToDictionary(g => g.Key, g => g.Select(l => l.Id).ToList());

            var result = new HashSet<int>();
            var queue = new Queue<int>();
            queue.Enqueue(managerId);
            while (queue.Count > 0)
            {
                if (!children.TryGetValue(queue.Dequeue(), out var kids)) continue;
                foreach (var kid in kids)
                    if (kid != managerId && result.Add(kid)) queue.Enqueue(kid);
            }
            return result;
        }
    }
}
