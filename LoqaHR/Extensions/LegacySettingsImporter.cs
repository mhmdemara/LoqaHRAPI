using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using LoqaHR.Services.Settings;

namespace LoqaHRAPI.Extensions
{
    /// <summary>
    /// One-time move of the settings that used to be in appsettings.json into each company's settings, so the
    /// switch to the database changes nothing. Runs at start-up for every company that was not imported yet
    /// (marker row <see cref="MarkerKey"/>); a company's own saved values are never overwritten. Secrets are stored encrypted. After it ran,
    /// the old sections (ERPEndPointConfig, Recruitment, Workflow, …) can be deleted from appsettings.json.
    /// </summary>
    public class LegacySettingsImporter : IHostedService
    {
        public const string MarkerKey = "_System.AppSettingsImported";

        private readonly IServiceScopeFactory _scopes;
        private readonly IConfiguration _config;
        private readonly ILogger<LegacySettingsImporter> _logger;

        public LegacySettingsImporter(IServiceScopeFactory scopes, IConfiguration config, ILogger<LegacySettingsImporter> logger)
        {
            _scopes = scopes;
            _config = config;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken ct)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var cache = scope.ServiceProvider.GetRequiredService<IMemoryCache>();
                var protector = scope.ServiceProvider.GetRequiredService<ISettingsProtector>();
                var imported = await ImportAsync(db, protector, ct);
                var encrypted = await EncryptPlainSecretsAsync(db, protector, ct);
                if (encrypted > 0) _logger.LogInformation("Encrypted {Count} secret settings stored in clear text", encrypted);
                foreach (var t in imported) TenantSettings.Invalidate(cache, t);
                if (imported.Count > 0)
                    _logger.LogInformation("Settings from appsettings.json copied to {Count} companies", imported.Count);
            }
            catch (Exception ex)
            {
                // never block the start-up: the defaults apply until the settings are saved from the screen
                _logger.LogError(ex, "Importing the settings from appsettings.json failed");
            }
        }

        public Task StopAsync(CancellationToken ct) => Task.CompletedTask;

        /// <summary>Secret settings saved before encryption existed (or typed into the table by hand) get encrypted.</summary>
        private static async Task<int> EncryptPlainSecretsAsync(AppDbContext db, ISettingsProtector protector, CancellationToken ct)
        {
            var secretKeys = TenantSettingsCatalog.All.Where(d => d.IsSecret).Select(d => d.Key).ToList();
            var rows = await db.ApplicationSettings.IgnoreQueryFilters()
                .Where(s => secretKeys.Contains(s.Key) && s.Value != null && s.Value != "" && !s.Value.StartsWith("enc:"))
                .ToListAsync(ct);
            foreach (var r in rows) r.Value = protector.Protect(r.Value!);
            if (rows.Count > 0) await db.SaveChangesAsync(ct);
            return rows.Count;
        }

        /// <summary>The values found in appsettings.json, normalized, without those equal to the default.</summary>
        public Dictionary<string, string> LegacyValues()
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (path, key) in TenantSettingsCatalog.LegacyConfig)
            {
                if (values.ContainsKey(key)) continue;          // the first source wins (App:WebUrl before Recruitment:PortalBaseUrl)
                var raw = _config[path];
                var def = TenantSettingsCatalog.Find(key);
                if (string.IsNullOrWhiteSpace(raw) || def == null) continue;
                if (raw.Trim() == "--") continue;                // placeholder used in the sample appsettings
                var (ok, value, _) = TenantSettings.Validate(def, raw);
                if (ok && !string.IsNullOrEmpty(value) && value != def.Default) values[key] = value;
            }
            return values;
        }

        private async Task<List<int>> ImportAsync(AppDbContext db, ISettingsProtector protector, CancellationToken ct)
        {
            var tenants = await db.Tenants.AsNoTracking().Select(t => t.Id).ToListAsync(ct);
            var done = await db.ApplicationSettings.IgnoreQueryFilters().AsNoTracking()
                .Where(s => s.Key == MarkerKey).Select(s => s.TenantId).Distinct().ToListAsync(ct);
            var todo = tenants.Except(done).ToList();
            if (todo.Count == 0) return todo;

            var shared = LegacyValues();
            // pull API keys were listed per company: Recruitment:Erp:Clients:0:TenantId / :ApiKey
            var apiKeys = new Dictionary<int, string>();
            foreach (var c in _config.GetSection("Recruitment:Erp:Clients").GetChildren())
                if (int.TryParse(c["TenantId"], out var tid) && !string.IsNullOrWhiteSpace(c["ApiKey"]))
                    apiKeys[tid] = c["ApiKey"]!.Trim();

            var existing = await db.ApplicationSettings.IgnoreQueryFilters().AsNoTracking()
                .Where(s => todo.Contains(s.TenantId)).Select(s => new { s.TenantId, s.Key }).ToListAsync(ct);
            var now = DateTime.UtcNow;
            foreach (var tenant in todo)
            {
                var has = existing.Where(e => e.TenantId == tenant).Select(e => e.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var values = new Dictionary<string, string>(shared, StringComparer.OrdinalIgnoreCase);
                if (apiKeys.TryGetValue(tenant, out var k)) values[TenantSettingsCatalog.Keys.HiresPullApiKey] = k;
                foreach (var (key, value) in values)
                    if (!has.Contains(key))
                        db.ApplicationSettings.Add(new ApplicationSetting
                        {
                            TenantId = tenant,
                            Key = key,
                            Value = TenantSettingsCatalog.Find(key)!.IsSecret ? protector.Protect(value) : value,
                            CreatedAt = now,
                            UpdatedAt = now,
                        });
                db.ApplicationSettings.Add(new ApplicationSetting { TenantId = tenant, Key = MarkerKey, Value = now.ToString("O"), CreatedAt = now, UpdatedAt = now });
            }
            await db.SaveChangesAsync(ct);
            return todo;
        }
    }
}
