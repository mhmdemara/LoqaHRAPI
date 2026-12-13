using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Reports;
using LoqaHR.Dtos.Reports;
using LoqaHR.Services.Performance;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Reports
{
    public interface IReportBuilderService
    {
        ResponseDTO Datasets();
        Task<ResponseDTO> Preview(ReportConfigDto config);
        Task<ResponseDTO> Saved(int userId);
        Task<ResponseDTO> Get(int id, int userId);
        Task<ResponseDTO> Save(SaveReportDto dto, int userId);
        Task<ResponseDTO> Delete(int id, int userId);
        Task<ResponseDTO> Run(int id, int userId);

        /// <summary>The report as Excel or CSV (null with an error message when it cannot run).</summary>
        Task<(byte[]? File, string Name, string? Error)> Export(int? id, ReportConfigDto? config, string format, int userId);

        Task<ResponseDTO> Keys();
        Task<ResponseDTO> CreateKey(CreateBiKeyDto dto, int userId);
        Task<ResponseDTO> RevokeKey(int id, int userId);
    }

    /// <summary>
    /// The report builder (datasets, preview, saved reports, Excel / CSV export) and the management of
    /// the Power BI feed keys. Reports belong to their owner; shared ones are visible to every HR user.
    /// </summary>
    public class ReportBuilderService : IReportBuilderService
    {
        public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
        private readonly WorkforceData _w;

        public ReportBuilderService(WorkforceData w) => _w = w;

        public static DatasetDto ToDto(DatasetDef d) => new()
        {
            Key = d.Key,
            DateField = d.DateField,
            Fields = d.Fields.Select(f => new DatasetFieldDto { Key = f.Key, Type = f.Type.ToString(), Options = f.Options }).ToList(),
        };

        public ResponseDTO Datasets() => ResponseDTO.Succeeded(PerformanceCore.Ok, ReportDatasets.All.Select(ToDto).ToList());

        /// <summary>Validates a configuration and runs it on its dataset.</summary>
        public static async Task<(ReportResultDto? Result, List<string> Errors)> Execute(WorkforceData w, ReportConfigDto c, int? limit = null)
        {
            var ds = ReportDatasets.Get(c.Dataset);
            if (ds == null) return (null, new() { "Unknown dataset" });
            var errors = ReportEngine.Validate(ds, c);
            if (errors.Count > 0) return (null, errors);
            var rows = await ds.Load(w, PerformanceCore.Date(c.From), PerformanceCore.Date(c.To));
            return (ReportEngine.Run(ds, c, rows, limit), errors);
        }

        public async Task<ResponseDTO> Preview(ReportConfigDto config)
        {
            var (result, errors) = await Execute(_w, config, Math.Min(config.Limit <= 0 ? 1000 : config.Limit, 5000));
            return result == null ? PerformanceCore.Fail(errors) : ResponseDTO.Succeeded(PerformanceCore.Ok, result);
        }

        // ------------------------------------------------------------------ saved reports

        private async Task<Dictionary<int, string>> NamesAsync(IEnumerable<int?> ids)
        {
            var list = ids.Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToList();
            if (list.Count == 0) return new();
            return await _w.Db.Users.AsNoTracking().Where(u => list.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => (u.FirstName + " " + (u.LastName ?? "")).Trim());
        }

        private IQueryable<ReportDefinitionModel> Visible(int userId) =>
            _w.Db.ReportDefinitions.Where(r => r.OwnerId == userId || r.IsShared);

        private static ReportConfigDto Config(ReportDefinitionModel r)
        {
            try { return JsonSerializer.Deserialize<ReportConfigDto>(r.ConfigJson, Json) ?? new ReportConfigDto { Dataset = r.Dataset }; }
            catch (JsonException) { return new ReportConfigDto { Dataset = r.Dataset }; }
        }

        private async Task<List<ReportDefinitionDto>> Dtos(List<ReportDefinitionModel> list, int userId)
        {
            var people = await NamesAsync(list.Select(r => (int?)r.OwnerId));
            return list.Select(r => new ReportDefinitionDto
            {
                Id = r.Id, Name = r.Name, Description = r.Description, Dataset = r.Dataset, Config = Config(r), IsShared = r.IsShared,
                IsMine = r.OwnerId == userId, OwnerName = people.TryGetValue(r.OwnerId, out var p) ? p : null,
                LastRunAt = r.LastRunAt, UpdatedAt = r.UpdatedAt,
            }).ToList();
        }

        public async Task<ResponseDTO> Saved(int userId)
        {
            var list = await Visible(userId).AsNoTracking().OrderByDescending(r => r.UpdatedAt).ToListAsync();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, await Dtos(list, userId));
        }

        public async Task<ResponseDTO> Get(int id, int userId)
        {
            var r = await Visible(userId).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return ResponseDTO.Error("Report not found");
            return ResponseDTO.Succeeded(PerformanceCore.Ok, (await Dtos(new() { r }, userId))[0]);
        }

        public async Task<ResponseDTO> Save(SaveReportDto dto, int userId)
        {
            var errors = new List<string>();
            var name = PerformanceCore.Clean(dto.Name, 150);
            if (name == null) errors.Add("Name is required");
            var ds = ReportDatasets.Get(dto.Config.Dataset);
            if (ds == null) errors.Add("Unknown dataset");
            else errors.AddRange(ReportEngine.Validate(ds, dto.Config));
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            ReportDefinitionModel r;
            if (dto.Id > 0)
            {
                var found = await _w.Db.ReportDefinitions.FirstOrDefaultAsync(x => x.Id == dto.Id);
                if (found == null) return ResponseDTO.Error("Report not found");
                if (found.OwnerId != userId) return ResponseDTO.Error("Only the owner can change this report; save a copy instead");
                r = found;
            }
            else
            {
                r = new ReportDefinitionModel { OwnerId = userId, CreatedBy = userId };
                _w.Db.ReportDefinitions.Add(r);
            }
            dto.Config.Dataset = ds!.Key;
            dto.Config.Limit = Math.Clamp(dto.Config.Limit <= 0 ? 1000 : dto.Config.Limit, 1, ReportEngine.MaxRows);
            r.Name = name!;
            r.Description = PerformanceCore.Clean(dto.Description, 500);
            r.Dataset = ds.Key;
            r.ConfigJson = JsonSerializer.Serialize(dto.Config, Json);
            r.IsShared = dto.IsShared;
            r.UpdatedBy = userId;
            await _w.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved", r.Id);
        }

        public async Task<ResponseDTO> Delete(int id, int userId)
        {
            var r = await _w.Db.ReportDefinitions.FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return ResponseDTO.Error("Report not found");
            if (r.OwnerId != userId) return ResponseDTO.Error("Only the owner can delete this report");
            _w.Db.ReportDefinitions.Remove(r);
            await _w.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Deleted");
        }

        public async Task<ResponseDTO> Run(int id, int userId)
        {
            var r = await Visible(userId).FirstOrDefaultAsync(x => x.Id == id);
            if (r == null) return ResponseDTO.Error("Report not found");
            var (result, errors) = await Execute(_w, Config(r));
            if (result == null) return PerformanceCore.Fail(errors);
            r.LastRunAt = DateTime.Now;
            await _w.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded(PerformanceCore.Ok, result);
        }

        public async Task<(byte[]? File, string Name, string? Error)> Export(int? id, ReportConfigDto? config, string format, int userId)
        {
            var title = "report";
            if (id is > 0)
            {
                var r = await Visible(userId).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
                if (r == null) return (null, "", "Report not found");
                config = Config(r);
                title = r.Name;
            }
            if (config == null) return (null, "", "Nothing to export");
            var (result, errors) = await Execute(_w, config, ReportEngine.MaxRows);
            if (result == null) return (null, "", string.Join(" | ", errors));
            string Header(ReportColumnDto c) => c.Fn == null ? c.Key : c.Field == null ? c.Fn : $"{c.Fn}({c.Field})";
            var safe = new string(title.Select(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_' ? ch : '-').ToArray()).Trim('-');
            if (safe.Length == 0) safe = "report";
            return format == "csv"
                ? (ReportEngine.ToCsv(result, Header), $"{safe}.csv", null)
                : (ReportEngine.ToExcel(title, result, Header), $"{safe}.xlsx", null);
        }

        // ------------------------------------------------------------------ BI feed keys

        public static string Hash(string key) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))).ToLowerInvariant();

        private static BiKeyDto KeyDto(BiFeedKeyModel k, Dictionary<int, string> people) => new()
        {
            Id = k.Id, Name = k.Name, Prefix = k.Prefix,
            Datasets = string.IsNullOrEmpty(k.Datasets) ? new() : k.Datasets.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
            CreatedAt = k.CreatedAt, ExpiresAt = k.ExpiresAt, LastUsedAt = k.LastUsedAt, RevokedAt = k.RevokedAt,
            CreatedByName = k.CreatedBy is { } c && people.TryGetValue(c, out var p) ? p : null,
        };

        public async Task<ResponseDTO> Keys()
        {
            var list = await _w.Db.BiFeedKeys.AsNoTracking().OrderBy(k => k.RevokedAt != null).ThenByDescending(k => k.CreatedAt).ToListAsync();
            var people = await NamesAsync(list.Select(k => k.CreatedBy));
            return ResponseDTO.Succeeded(PerformanceCore.Ok, list.Select(k => KeyDto(k, people)).ToList());
        }

        public async Task<ResponseDTO> CreateKey(CreateBiKeyDto dto, int userId)
        {
            var errors = new List<string>();
            var name = PerformanceCore.Clean(dto.Name, 100);
            if (name == null) errors.Add("Name is required");
            var datasets = dto.Datasets.Select(d => ReportDatasets.Get(d)?.Key).ToList();
            if (datasets.Any(d => d == null)) errors.Add("Unknown dataset");
            if (dto.ValidDays is < 1 or > 730) errors.Add("Validity is 1 to 730 days");
            if (await _w.Db.BiFeedKeys.CountAsync(k => k.RevokedAt == null) >= 20) errors.Add("Revoke unused keys first (20 active keys at most)");
            if (errors.Count > 0) return PerformanceCore.Fail(errors);

            var secret = "lqbi_" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
            var key = new BiFeedKeyModel
            {
                Name = name!, Prefix = secret[..12], KeyHash = Hash(secret),
                Datasets = datasets.Count == 0 ? null : string.Join(",", datasets.Distinct()),
                ExpiresAt = dto.ValidDays is { } days ? DateTime.Now.AddDays(days) : null,
                CreatedBy = userId, UpdatedBy = userId,
            };
            _w.Db.BiFeedKeys.Add(key);
            await _w.Db.SaveChangesAsync();
            var people = await NamesAsync(new int?[] { userId });
            return ResponseDTO.Succeeded("Saved", new BiKeyCreatedDto { Key = KeyDto(key, people), Secret = secret });
        }

        public async Task<ResponseDTO> RevokeKey(int id, int userId)
        {
            var k = await _w.Db.BiFeedKeys.FirstOrDefaultAsync(x => x.Id == id);
            if (k == null) return ResponseDTO.Error("Key not found");
            if (k.RevokedAt != null) return ResponseDTO.Error("The key is already revoked");
            k.RevokedAt = DateTime.Now;
            k.UpdatedBy = userId;
            await _w.Db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }
    }
}
