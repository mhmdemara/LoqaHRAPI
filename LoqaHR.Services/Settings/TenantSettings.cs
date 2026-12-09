using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models;
using LoqaHR.Dtos.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LoqaHR.Services.Settings
{
    /// <summary>
    /// The settings of one company at a point in time: its saved values over the catalog defaults.
    /// Unknown keys and unreadable values fall back to the default.
    /// </summary>
    public sealed class TenantSettingsSnapshot
    {
        private readonly IReadOnlyDictionary<string, string?> _values;

        public TenantSettingsSnapshot(int? tenantId, IReadOnlyDictionary<string, string?> values)
        {
            TenantId = tenantId;
            _values = values;
        }

        public static readonly TenantSettingsSnapshot Defaults = new(null, new Dictionary<string, string?>());

        public int? TenantId { get; }

        /// <summary>The company saved its own value for this key.</summary>
        public bool IsCustom(string key) => _values.ContainsKey(key);

        public string? Raw(string key) => _values.TryGetValue(key, out var v) ? v : null;

        public string String(string key)
        {
            var def = TenantSettingsCatalog.Find(key)?.Default ?? "";
            return _values.TryGetValue(key, out var v) && v != null ? v : def;
        }

        public string? OptionalString(string key)
        {
            var s = String(key);
            return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        }

        public int Int(string key)
        {
            var def = TenantSettingsCatalog.Find(key);
            var fallback = int.TryParse(def?.Default, out var d) ? d : 0;
            if (!_values.TryGetValue(key, out var v) || !int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)) return fallback;
            if (def?.Min is int min && i < min) return fallback;
            if (def?.Max is int max && i > max) return fallback;
            return i;
        }

        public bool Bool(string key)
        {
            var fallback = string.Equals(TenantSettingsCatalog.Find(key)?.Default, "true", StringComparison.OrdinalIgnoreCase);
            return _values.TryGetValue(key, out var v) && bool.TryParse(v, out var b) ? b : fallback;
        }

        public TimeZoneInfo TimeZone()
        {
            var id = OptionalString(TenantSettingsCatalog.Keys.TimeZone);
            if (id == null) return TimeZoneInfo.Utc;
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); } catch { return TimeZoneInfo.Utc; }
        }
    }

    /// <summary>Per-company settings (ApplicationSettings table + <see cref="TenantSettingsCatalog"/> defaults).</summary>
    public interface ITenantSettings
    {
        /// <summary>The settings of the company of the current request / job scope (defaults when there is none).</summary>
        TenantSettingsSnapshot Current { get; }

        /// <summary>The settings of another company (jobs that work across companies).</summary>
        TenantSettingsSnapshot For(int tenantId);

        Task<TenantSettingsSnapshot> CurrentAsync();
        Task<TenantSettingsSnapshot> ForAsync(int tenantId);

        /// <summary>The settings screen: every setting with its value (secrets hidden).</summary>
        Task<ResponseDTO> GetForEditAsync();

        Task<ResponseDTO> SaveAsync(SaveTenantSettingsDto dto, int userId);

        /// <summary>The company whose secret setting <paramref name="key"/> equals <paramref name="value"/> (API keys).</summary>
        Task<int?> TenantOfSecretAsync(string key, string? value);
    }

    public class TenantSettings : ITenantSettings
    {
        /// <summary>A cached company is re-checked against the database (one tiny query) at most this often.</summary>
        private static readonly TimeSpan RecheckEvery = TimeSpan.FromSeconds(15);

        /// <summary>Row whose value changes on every save: lets every server notice a save made on another one.</summary>
        public const string VersionKey = "_System.SettingsVersion";

        private readonly AppDbContext _db;
        private readonly IMemoryCache _cache;
        private readonly ISettingsProtector _protector;
        private TenantSettingsSnapshot? _current;

        public TenantSettings(AppDbContext db, IMemoryCache cache, ISettingsProtector protector)
        {
            _db = db;
            _cache = cache;
            _protector = protector;
        }

        private sealed class Entry
        {
            public required TenantSettingsSnapshot Snapshot { get; init; }
            public required string? Version { get; init; }
            public DateTime CheckedAt { get; set; }
        }

        private int? TenantId => _db.CurrentTenantId is > 0 ? _db.CurrentTenantId : null;

        private static string CacheKey(int tenantId) => $"tenant-settings:{tenantId}";

        /// <summary>Drops the cached settings of a company on this server (other servers notice the new version).</summary>
        public static void Invalidate(IMemoryCache cache, int tenantId) => cache.Remove(CacheKey(tenantId));

        public TenantSettingsSnapshot Current => _current ??= TenantId is int t ? For(t) : TenantSettingsSnapshot.Defaults;

        public async Task<TenantSettingsSnapshot> CurrentAsync() =>
            _current ??= TenantId is int t ? await ForAsync(t) : TenantSettingsSnapshot.Defaults;

        private IQueryable<ApplicationSetting> Rows(int tenantId) =>
            _db.ApplicationSettings.IgnoreQueryFilters().AsNoTracking().Where(s => s.TenantId == tenantId);

        private IQueryable<string?> VersionQuery(int tenantId) =>
            Rows(tenantId).Where(s => s.Key == VersionKey).Select(s => s.Value);

        public TenantSettingsSnapshot For(int tenantId)
        {
            var now = DateTime.UtcNow;
            if (_cache.TryGetValue(CacheKey(tenantId), out Entry? hit) && hit != null)
            {
                if (now - hit.CheckedAt < RecheckEvery) return hit.Snapshot;
                if (VersionQuery(tenantId).FirstOrDefault() == hit.Version) { hit.CheckedAt = now; return hit.Snapshot; }
            }
            var rows = Rows(tenantId).Select(s => new { s.Key, s.Value }).ToList();
            return Store(tenantId, rows.Select(r => (r.Key, r.Value)), now);
        }

        public async Task<TenantSettingsSnapshot> ForAsync(int tenantId)
        {
            var now = DateTime.UtcNow;
            if (_cache.TryGetValue(CacheKey(tenantId), out Entry? hit) && hit != null)
            {
                if (now - hit.CheckedAt < RecheckEvery) return hit.Snapshot;
                if (await VersionQuery(tenantId).FirstOrDefaultAsync() == hit.Version) { hit.CheckedAt = now; return hit.Snapshot; }
            }
            var rows = await Rows(tenantId).Select(s => new { s.Key, s.Value }).ToListAsync();
            return Store(tenantId, rows.Select(r => (r.Key, r.Value)), now);
        }

        /// <summary>Only catalog keys count (other rows of the table, e.g. CurrencySymbol, are not settings of this kind).
        /// Secrets are decrypted here, in memory only.</summary>
        private TenantSettingsSnapshot Store(int tenantId, IEnumerable<(string Key, string? Value)> rows, DateTime now)
        {
            var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            string? version = null;
            foreach (var (key, value) in rows)
            {
                if (key == VersionKey) { version = value; continue; }
                var def = TenantSettingsCatalog.Find(key);
                if (def != null) values[def.Key] = def.IsSecret ? _protector.Unprotect(value) : value;
            }
            var snap = new TenantSettingsSnapshot(tenantId, values);
            _cache.Set(CacheKey(tenantId), new Entry { Snapshot = snap, Version = version, CheckedAt = now }, TimeSpan.FromHours(1));
            return snap;
        }

        // ------------------------------------------------------------------ screen

        public async Task<ResponseDTO> GetForEditAsync()
        {
            if (TenantId is not int tenant) return ResponseDTO.Error("No company");
            var snap = await ForAsync(tenant);
            var dto = new TenantSettingsDto
            {
                Groups = TenantSettingsCatalog.Groups.ToList(),
                Settings = TenantSettingsCatalog.All.Select(d => new TenantSettingDto
                {
                    Key = d.Key,
                    Group = d.Group,
                    Kind = d.Kind.ToString(),
                    Default = d.IsSecret ? "" : d.Default,
                    Value = d.IsSecret ? null : snap.String(d.Key),
                    IsCustom = snap.IsCustom(d.Key),
                    HasValue = d.IsSecret && !string.IsNullOrEmpty(snap.Raw(d.Key)),
                    Min = d.Min,
                    Max = d.Max,
                    MaxLength = d.MaxLength,
                    Options = d.Options,
                    CanGenerate = d.CanGenerate,
                }).ToList(),
            };
            return ResponseDTO.Succeeded("Done", dto);
        }

        public async Task<ResponseDTO> SaveAsync(SaveTenantSettingsDto dto, int userId)
        {
            if (TenantId is not int tenant) return ResponseDTO.Error("No company");
            if (dto == null) return ResponseDTO.Error("Invalid data");

            var errors = new List<SettingErrorDto>();
            var changes = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);   // null = back to the default

            foreach (var key in dto.Reset ?? new())
            {
                var def = TenantSettingsCatalog.Find(key);
                if (def == null) errors.Add(new() { Key = key, Message = "Unknown setting" });
                else changes[def.Key] = null;
            }
            foreach (var (key, raw) in dto.Values ?? new())
            {
                var def = TenantSettingsCatalog.Find(key);
                if (def == null) { errors.Add(new() { Key = key, Message = "Unknown setting" }); continue; }
                if (def.IsSecret && raw == "") continue;   // the screen never has the secret: empty = keep it
                if (raw == null) { changes[def.Key] = null; continue; }
                var (ok, normalized, message) = Validate(def, raw);
                if (!ok) errors.Add(new() { Key = def.Key, Message = message! });
                else changes[def.Key] = normalized == def.Default && !def.IsSecret ? null : normalized;
            }

            // a pull API key identifies the company: it must not be used by another one
            if (changes.TryGetValue(TenantSettingsCatalog.Keys.HiresPullApiKey, out var apiKey) && !string.IsNullOrEmpty(apiKey))
            {
                var owner = await TenantOfSecretAsync(TenantSettingsCatalog.Keys.HiresPullApiKey, apiKey);
                if (owner != null && owner != tenant)
                    errors.Add(new() { Key = TenantSettingsCatalog.Keys.HiresPullApiKey, Message = "This API key is already used. Generate a new one." });
            }
            if (errors.Count > 0) return ResponseDTO.ErrorData(errors.Count == 1 ? errors[0].Message : "Validation failed", errors);
            if (changes.Count == 0) return ResponseDTO.Succeeded("Nothing changed");

            var keys = changes.Keys.ToList();
            var rows = await _db.ApplicationSettings.Where(s => keys.Contains(s.Key)).ToListAsync();
            var now = DateTime.UtcNow;
            foreach (var (key, value) in changes)
            {
                var existing = rows.Where(r => string.Equals(r.Key, key, StringComparison.OrdinalIgnoreCase)).ToList();
                if (value == null)
                {
                    _db.ApplicationSettings.RemoveRange(existing);
                    continue;
                }
                // secrets are stored encrypted, never as typed
                var stored = TenantSettingsCatalog.Find(key)!.IsSecret ? _protector.Protect(value) : value;
                var row = existing.FirstOrDefault();
                if (row == null)
                {
                    _db.ApplicationSettings.Add(new ApplicationSetting { Key = key, Value = stored, TenantId = tenant, CreatedBy = userId, CreatedAt = now });
                }
                else
                {
                    if (row.Value != stored) { row.Value = stored; row.UpdatedBy = userId; row.UpdatedAt = now; }
                    _db.ApplicationSettings.RemoveRange(existing.Skip(1));   // duplicates of older versions
                }
            }
            await BumpVersionAsync(tenant, userId, now);
            await _db.SaveChangesAsync();
            Invalidate(_cache, tenant);
            _current = null;
            return ResponseDTO.Succeeded("Saved");
        }

        /// <summary>A new version for the company: the other servers reload its settings within seconds.</summary>
        private async Task BumpVersionAsync(int tenant, int userId, DateTime now)
        {
            var row = await _db.ApplicationSettings.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.TenantId == tenant && s.Key == VersionKey);
            var version = Guid.NewGuid().ToString("N");
            if (row == null) _db.ApplicationSettings.Add(new ApplicationSetting { TenantId = tenant, Key = VersionKey, Value = version, CreatedBy = userId, CreatedAt = now, UpdatedAt = now });
            else { row.Value = version; row.UpdatedBy = userId; row.UpdatedAt = now; }
        }

        public async Task<int?> TenantOfSecretAsync(string key, string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var rows = await _db.ApplicationSettings.IgnoreQueryFilters().AsNoTracking()
                .Where(s => s.Key == key && s.Value != null && s.Value != "")
                .Select(s => new { s.TenantId, s.Value }).ToListAsync();
            var given = Encoding.UTF8.GetBytes(value.Trim());
            foreach (var r in rows)
            {
                var plain = _protector.Unprotect(r.Value);
                if (string.IsNullOrEmpty(plain)) continue;
                var expected = Encoding.UTF8.GetBytes(plain);
                if (given.Length == expected.Length && CryptographicOperations.FixedTimeEquals(given, expected)) return (int?)r.TenantId;
            }
            return null;
        }

        // ------------------------------------------------------------------ validation

        public static (bool Ok, string? Value, string? Message) Validate(SettingDefinition def, string raw)
        {
            var v = raw.Trim();
            if (v.Length > def.MaxLength) return (false, null, $"At most {def.MaxLength} characters");
            switch (def.Kind)
            {
                case SettingKind.Bool:
                    return bool.TryParse(v, out var b) ? (true, b ? "true" : "false", null) : (false, null, "Must be true or false");
                case SettingKind.Int:
                    if (!int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)) return (false, null, "Must be a whole number");
                    if (def.Min is int min && i < min) return (false, null, $"Must be at least {min}");
                    if (def.Max is int max && i > max) return (false, null, $"Must be at most {max}");
                    return (true, i.ToString(CultureInfo.InvariantCulture), null);
                case SettingKind.Url:
                    if (v.Length == 0) return (true, "", null);
                    return Uri.TryCreate(v, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp)
                        ? (true, v.TrimEnd('/'), null)
                        : (false, null, "Must be a full http(s) address");
                case SettingKind.Select:
                    var match = def.Options?.FirstOrDefault(o => string.Equals(o, v, StringComparison.OrdinalIgnoreCase));
                    return match != null ? (true, match, null) : (false, null, $"Must be one of: {string.Join(", ", def.Options ?? Array.Empty<string>())}");
                case SettingKind.TimeZone:
                    if (v.Length == 0) return (true, "", null);
                    try { TimeZoneInfo.FindSystemTimeZoneById(v); return (true, v, null); }
                    catch { return (false, null, "Unknown time zone"); }
                default:
                    return (true, v, null);
            }
        }
    }
}
