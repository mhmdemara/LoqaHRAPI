using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Settings
{
    /// <summary>
    /// Encrypts the secret settings (ERP client secret, API keys…) before they are stored: AES-256-GCM,
    /// stored as "enc:v1:" + base64(nonce | tag | cipher). Someone who reads the database alone can't use them.
    ///
    /// Key: "SettingsEncryption:Key" in appsettings / environment (base64 of 32 bytes). When it is not set, a key
    /// is created once in App_Data/settings-encryption.key next to the application. With more than one server,
    /// every server must have the same key: copy that file's content into SettingsEncryption:Key on each server.
    /// </summary>
    public interface ISettingsProtector
    {
        string Protect(string plain);

        /// <summary>The plain value; a value that is not encrypted (older rows) is returned as is.</summary>
        string? Unprotect(string? stored);

        bool IsProtected(string? stored);
    }

    public sealed class SettingsProtector : ISettingsProtector
    {
        private const string Prefix = "enc:v1:";
        private const int NonceSize = 12, TagSize = 16;
        public const string ConfigKey = "SettingsEncryption:Key";

        private readonly byte[] _key;

        public SettingsProtector(IConfiguration config, ILogger<SettingsProtector>? logger = null)
        {
            _key = LoadKey(config, logger);
        }

        public bool IsProtected(string? stored) => stored != null && stored.StartsWith(Prefix, StringComparison.Ordinal);

        public string Protect(string plain)
        {
            var data = Encoding.UTF8.GetBytes(plain);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var tag = new byte[TagSize];
            var cipher = new byte[data.Length];
            using (var aes = new AesGcm(_key, TagSize)) aes.Encrypt(nonce, data, cipher, tag);
            var all = new byte[NonceSize + TagSize + cipher.Length];
            nonce.CopyTo(all, 0);
            tag.CopyTo(all, NonceSize);
            cipher.CopyTo(all, NonceSize + TagSize);
            return Prefix + Convert.ToBase64String(all);
        }

        public string? Unprotect(string? stored)
        {
            if (!IsProtected(stored)) return stored;
            try
            {
                var all = Convert.FromBase64String(stored![Prefix.Length..]);
                if (all.Length < NonceSize + TagSize) return null;
                var plain = new byte[all.Length - NonceSize - TagSize];
                using var aes = new AesGcm(_key, TagSize);
                aes.Decrypt(all.AsSpan(0, NonceSize), all.AsSpan(NonceSize + TagSize), all.AsSpan(NonceSize, TagSize), plain);
                return Encoding.UTF8.GetString(plain);
            }
            catch (Exception ex) when (ex is FormatException or CryptographicException)
            {
                // wrong key (e.g. a server with another SettingsEncryption:Key): treated as not set
                return null;
            }
        }

        private static byte[] LoadKey(IConfiguration config, ILogger? logger)
        {
            var configured = config[ConfigKey];
            if (!string.IsNullOrWhiteSpace(configured))
            {
                var k = Convert.FromBase64String(configured.Trim());
                if (k.Length != 32) throw new InvalidOperationException($"{ConfigKey} must be the base64 of 32 bytes");
                return k;
            }

            var folder = Path.Combine(AppContext.BaseDirectory, "App_Data");
            var file = Path.Combine(folder, "settings-encryption.key");
            if (File.Exists(file)) return Convert.FromBase64String(File.ReadAllText(file).Trim());

            Directory.CreateDirectory(folder);
            var key = RandomNumberGenerator.GetBytes(32);
            File.WriteAllText(file, Convert.ToBase64String(key));
            logger?.LogWarning("No {Key} configured: created {File}. Keep this file (or put its content in {Key}); " +
                               "every server must use the same key.", ConfigKey, file, ConfigKey);
            return key;
        }
    }
}
