using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models.Reports;
using LoqaHR.Dtos.Reports;
using LoqaHR.Services.BackgroundJobs.Core;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LoqaHR.Services.Reports
{
    public enum BiFeedStatus
    {
        Ok,
        Unauthorized,
        Forbidden,
        NotFound,
        Invalid,
    }

    public sealed record BiFeedResult(BiFeedStatus Status, object? Data = null, string? Error = null);

    public interface IBiFeedService
    {
        Task<BiFeedResult> DatasetsAsync(string? apiKey);
        Task<BiFeedResult> DatasetAsync(string? apiKey, string dataset, string? from, string? to);
        Task<BiFeedResult> ReportAsync(string? apiKey, int id);
    }

    /// <summary>
    /// The data feed for Power BI (or any BI tool): no user token, the tool sends a key of the company in
    /// "X-Api-Key". The key's hash finds the company; the work then runs inside that company's scope, so
    /// every query keeps the company filters. Rows are flat JSON objects (one per record).
    /// </summary>
    public class BiFeedService : IBiFeedService
    {
        private readonly AppDbContext _db;
        private readonly IServiceProvider _services;

        public BiFeedService(AppDbContext db, IServiceProvider services)
        {
            _db = db;
            _services = services;
        }

        private async Task<BiFeedKeyModel?> FindAsync(string? apiKey)
        {
            if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Length > 200 || !apiKey.StartsWith("lqbi_")) return null;
            var hash = ReportBuilderService.Hash(apiKey.Trim());
            var key = await _db.BiFeedKeys.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(k => k.KeyHash == hash);
            if (key == null || key.RevokedAt != null || (key.ExpiresAt != null && key.ExpiresAt < DateTime.Now)) return null;
            return key;
        }

        private static bool Allowed(BiFeedKeyModel key, string dataset) =>
            string.IsNullOrEmpty(key.Datasets) || key.Datasets.Split(',').Contains(dataset, StringComparer.OrdinalIgnoreCase);

        private async Task<BiFeedResult> AsTenant(string? apiKey, Func<BiFeedKeyModel, IServiceProvider, Task<BiFeedResult>> work)
        {
            var key = await FindAsync(apiKey);
            if (key == null) return new BiFeedResult(BiFeedStatus.Unauthorized);
            BiFeedResult result = new(BiFeedStatus.Invalid);
            await TenantScope.RunAsync(_services, key.TenantId, async sp =>
            {
                result = await work(key, sp);
                // last use, at most once a minute
                var db = sp.GetRequiredService<AppDbContext>();
                var tracked = await db.BiFeedKeys.FirstOrDefaultAsync(k => k.Id == key.Id);
                if (tracked != null && (tracked.LastUsedAt == null || tracked.LastUsedAt < DateTime.Now.AddMinutes(-1)))
                {
                    tracked.LastUsedAt = DateTime.Now;
                    await db.SaveChangesAsync();
                }
            });
            return result;
        }

        private static List<Dictionary<string, object?>> Objects(ReportResultDto r) =>
            r.Rows.Select(row =>
            {
                var o = new Dictionary<string, object?>();
                for (var i = 0; i < r.Columns.Count; i++) o[r.Columns[i].Key.Replace(':', '_')] = row[i];
                return o;
            }).ToList();

        public Task<BiFeedResult> DatasetsAsync(string? apiKey) => AsTenant(apiKey, (key, _) =>
            Task.FromResult(new BiFeedResult(BiFeedStatus.Ok,
                ReportDatasets.All.Where(d => Allowed(key, d.Key)).Select(ReportBuilderService.ToDto).ToList())));

        public Task<BiFeedResult> DatasetAsync(string? apiKey, string dataset, string? from, string? to) => AsTenant(apiKey, async (key, sp) =>
        {
            var ds = ReportDatasets.Get(dataset);
            if (ds == null) return new BiFeedResult(BiFeedStatus.NotFound, Error: "Unknown dataset");
            if (!Allowed(key, ds.Key)) return new BiFeedResult(BiFeedStatus.Forbidden, Error: "This key cannot read this dataset");
            var rows = await ds.Load(sp.GetRequiredService<WorkforceData>(), Performance.PerformanceCore.Date(from), Performance.PerformanceCore.Date(to));
            foreach (var row in rows)
                foreach (var k in row.Keys.ToList())
                    if (row[k] is DateTime d) row[k] = d.ToString("yyyy-MM-dd");
            return new BiFeedResult(BiFeedStatus.Ok, rows);
        });

        public Task<BiFeedResult> ReportAsync(string? apiKey, int id) => AsTenant(apiKey, async (key, sp) =>
        {
            var db = sp.GetRequiredService<AppDbContext>();
            var report = await db.ReportDefinitions.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id && r.IsShared);
            if (report == null) return new BiFeedResult(BiFeedStatus.NotFound, Error: "Report not found (only shared reports are published)");
            if (!Allowed(key, report.Dataset)) return new BiFeedResult(BiFeedStatus.Forbidden, Error: "This key cannot read this dataset");
            var config = System.Text.Json.JsonSerializer.Deserialize<ReportConfigDto>(report.ConfigJson, ReportBuilderService.Json) ?? new ReportConfigDto();
            var (result, errors) = await ReportBuilderService.Execute(sp.GetRequiredService<WorkforceData>(), config, ReportEngine.MaxRows);
            return result == null
                ? new BiFeedResult(BiFeedStatus.Invalid, Error: string.Join(" | ", errors))
                : new BiFeedResult(BiFeedStatus.Ok, Objects(result));
        });
    }
}
