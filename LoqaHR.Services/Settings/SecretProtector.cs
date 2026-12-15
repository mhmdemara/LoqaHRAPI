using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Settings
{
    public interface ISecretProtector
    {
        /// <summary>Encrypts a secret setting for storage ("enc:v1:…").</summary>
        string Protect(string plain);

        /// <summary>The plain value of a stored secret; values saved before encryption are returned as they are.</summary>
        string? Unprotect(string? stored);
    }

    /// <summary>
    /// AES-256-GCM for the secret company settings (API keys, ERP secrets) in the ApplicationSettings table.
    /// Key: "SettingsEncryption:Key" (base64, 32 bytes) from the configuration or an environment variable
    /// (SettingsEncryption__Key). Without it a key is derived from JWT:Secret (HKDF), which keeps working but
    /// ties the secrets to the JWT secret; both keys are tried when reading, so adding the dedicated key later
    /// keeps older values readable (they are re-encrypted with it when saved again).
    /// </summary>
    public sealed class SecretProtector : ISecretProtector
    {
        private const string Prefix = "enc:v1:";
        private const int NonceSize = 12;
        private const int TagSize = 16;
        private readonly byte[] _key;
        private readonly byte[][] _readKeys;

        public SecretProtector(IConfiguration config, ILogger<SecretProtector>? logger = null)
        {
            var keys = new List<byte[]>();
            var configured = config["SettingsEncryption:Key"];
            if (!string.IsNullOrWhiteSpace(configured))
            {
                try
                {
                    var k = Convert.FromBase64String(configured.Trim());
                    if (k.Length == 32) keys.Add(k);
                    else logger?.LogError("SettingsEncryption:Key must be 32 bytes (base64); it is ignored");
                }
                catch (FormatException)
                {
                    logger?.LogError("SettingsEncryption:Key is not valid base64; it is ignored");
                }
            }
            var jwt = config["JWT:Secret"];
            if (!string.IsNullOrEmpty(jwt))
                keys.Add(HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(jwt), 32, info: Encoding.UTF8.GetBytes("LoqaHR.Settings.v1")));
            if (keys.Count == 0) throw new InvalidOperationException("Set SettingsEncryption:Key (or JWT:Secret) to store secret settings");
            if (string.IsNullOrWhiteSpace(configured))
                logger?.LogWarning("SettingsEncryption:Key is not set: secret settings are encrypted with a key derived from JWT:Secret");
            _key = keys[0];
            _readKeys = keys.ToArray();
        }

        public string Protect(string plain)
        {
            if (string.IsNullOrEmpty(plain) || plain.StartsWith(Prefix, StringComparison.Ordinal)) return plain;
            var data = Encoding.UTF8.GetBytes(plain);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var cipher = new byte[data.Length];
            var tag = new byte[TagSize];
            using (var aes = new AesGcm(_key, TagSize)) aes.Encrypt(nonce, data, cipher, tag);
            var all = new byte[NonceSize + TagSize + cipher.Length];
            nonce.CopyTo(all, 0);
            tag.CopyTo(all, NonceSize);
            cipher.CopyTo(all, NonceSize + TagSize);
            return Prefix + Convert.ToBase64String(all);
        }

        public string? Unprotect(string? stored)
        {
            if (string.IsNullOrEmpty(stored) || !stored.StartsWith(Prefix, StringComparison.Ordinal)) return stored;
            byte[] all;
            try { all = Convert.FromBase64String(stored[Prefix.Length..]); }
            catch (FormatException) { return null; }
            if (all.Length < NonceSize + TagSize) return null;
            var nonce = all.AsSpan(0, NonceSize);
            var tag = all.AsSpan(NonceSize, TagSize);
            var cipher = all.AsSpan(NonceSize + TagSize);
            var plain = new byte[cipher.Length];
            foreach (var key in _readKeys)
            {
                try
                {
                    using var aes = new AesGcm(key, TagSize);
                    aes.Decrypt(nonce, cipher, tag, plain);
                    return Encoding.UTF8.GetString(plain);
                }
                catch (CryptographicException)
                {
                    // try the next key
                }
            }
            return null;   // the key changed: the secret must be entered again
        }
    }
}
