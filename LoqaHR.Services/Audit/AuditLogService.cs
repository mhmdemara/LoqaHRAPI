using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Audit;
using LoqaHR.Dtos.Audit;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Audit
{
    /// <summary>
    /// Reads the audit trail written by AppDbContext.SaveChanges.
    /// A company sees its own rows (query filter); the platform admin (allCompanies) sees every company.
    /// </summary>
    public interface IAuditLogService
    {
        Task<ResponseDTO> GetLogs(AuditLogFilterDto filter, bool allCompanies);
        Task<ResponseDTO> GetLog(long id, bool allCompanies);
        Task<ResponseDTO> GetEntityNames(bool allCompanies);
    }

    public class AuditLogService : IAuditLogService
    {
        private const string Ok = "Done";
        private readonly AppDbContext _db;

        public AuditLogService(AppDbContext db)
        {
            _db = db;
        }

        private IQueryable<AuditLogEntry> Logs(bool allCompanies) =>
            allCompanies ? _db.AuditLogs.IgnoreQueryFilters().AsNoTracking() : _db.AuditLogs.AsNoTracking();

        public async Task<ResponseDTO> GetLogs(AuditLogFilterDto filter, bool allCompanies)
        {
            filter ??= new AuditLogFilterDto();
            var page = Math.Max(1, filter.PageIndex ?? 1);
            var pageSize = Math.Clamp(filter.PageSize ?? 50, 1, 500);

            var query = Logs(allCompanies);
            if (!string.IsNullOrWhiteSpace(filter.EntityName)) query = query.Where(l => l.EntityName == filter.EntityName);
            if (!string.IsNullOrWhiteSpace(filter.EntityId)) query = query.Where(l => l.EntityId == filter.EntityId);
            if (!string.IsNullOrWhiteSpace(filter.Action)) query = query.Where(l => l.Action == filter.Action);
            if (filter.UserId.HasValue) query = query.Where(l => l.UserId == filter.UserId);
            // dates are whole days (UTC); "to" includes the whole day
            if (filter.FromDate.HasValue) query = query.Where(l => l.CreatedAt >= filter.FromDate.Value.Date);
            if (filter.ToDate.HasValue)
            {
                var end = filter.ToDate.Value.Date.AddDays(1);
                query = query.Where(l => l.CreatedAt < end);
            }
            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = filter.Search.Trim();
                query = query.Where(l => (l.UserName != null && l.UserName.Contains(s))
                    || (l.Path != null && l.Path.Contains(s))
                    || l.Changes.Contains(s));
            }

            var total = await query.CountAsync();
            var rows = await query.OrderByDescending(l => l.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(l => new AuditLogDto
                {
                    Id = l.Id,
                    TenantId = l.TenantId,
                    EntityName = l.EntityName,
                    EntityId = l.EntityId,
                    Action = l.Action,
                    Changes = l.Changes,
                    UserId = l.UserId,
                    UserName = l.UserName,
                    IpAddress = l.IpAddress,
                    Path = l.Path,
                    CreatedAt = l.CreatedAt,
                })
                .ToListAsync();

            return ResponseDTO.SuccessPaginatedRes(rows, total, page, pageSize, Ok);
        }

        public async Task<ResponseDTO> GetLog(long id, bool allCompanies)
        {
            var row = await Logs(allCompanies).Where(l => l.Id == id)
                .Select(l => new AuditLogDto
                {
                    Id = l.Id,
                    TenantId = l.TenantId,
                    EntityName = l.EntityName,
                    EntityId = l.EntityId,
                    Action = l.Action,
                    Changes = l.Changes,
                    UserId = l.UserId,
                    UserName = l.UserName,
                    IpAddress = l.IpAddress,
                    Path = l.Path,
                    CreatedAt = l.CreatedAt,
                })
                .FirstOrDefaultAsync();
            return row == null ? ResponseDTO.Error("Audit entry not found") : ResponseDTO.Succeeded(Ok, row);
        }

        public async Task<ResponseDTO> GetEntityNames(bool allCompanies)
        {
            var names = await Logs(allCompanies).Select(l => l.EntityName).Distinct().OrderBy(n => n).ToListAsync();
            return ResponseDTO.Succeeded(Ok, names);
        }
    }
}
