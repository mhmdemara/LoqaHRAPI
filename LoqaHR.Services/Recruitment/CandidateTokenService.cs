using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace LoqaHR.Services.Recruitment;

public sealed class CandidateIdentity
{
    public int CandidateId { get; init; }
    public int TenantId { get; init; }
    public string Email { get; init; } = string.Empty;
}

public interface ICandidateTokenService
{
    (string Token, DateTime ExpiresAt) Create(int candidateId, int tenantId, string email);

    /// <summary>Null when the token is not a valid, unexpired candidate token.</summary>
    CandidateIdentity? Validate(string token);

    /// <summary>Signature of a public link (e.g. the calendar file of an interview).</summary>
    string SignLink(string data);

    bool VerifyLink(string data, string? signature);
}

/// <summary>
/// Careers portal token: a standard HS256 JWT signed with JWT:Secret but with its OWN audience
/// ("{JWT:ValidAudience}:candidates") and typ=candidate. The employee "Bearer" scheme refuses it
/// (wrong audience) and the "Candidate" scheme refuses employee tokens, so a candidate can never
/// call internal endpoints. Written without extra packages so it can be unit tested.
/// </summary>
public class CandidateTokenService : ICandidateTokenService
{
    public const string ClaimCandidateId = "candidate_id";
    public const string ClaimTenantId = "tenant_id";
    public const string ClaimType = "typ";
    public const string TypeValue = "candidate";

    private readonly byte[] _key;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly TimeSpan _lifetime;

    public CandidateTokenService(IConfiguration configuration)
        : this(configuration["JWT:Secret"] ?? throw new InvalidOperationException("JWT:Secret is missing"),
               configuration["JWT:ValidIssuer"] ?? "ess",
               (configuration["JWT:ValidAudience"] ?? "ess") + ":candidates",
               TimeSpan.FromHours(double.TryParse(configuration["Recruitment:CandidateTokenHours"], out var h) && h > 0 ? h : 8))
    {
    }

    public CandidateTokenService(string secret, string issuer, string audience, TimeSpan lifetime)
    {
        _key = Encoding.UTF8.GetBytes(secret);
        if (_key.Length < 32) throw new InvalidOperationException("JWT:Secret must be at least 32 bytes");
        _issuer = issuer;
        _audience = audience;
        _lifetime = lifetime;
    }

    public string Audience => _audience;

    public (string Token, DateTime ExpiresAt) Create(int candidateId, int tenantId, string email)
    {
        var now = DateTimeOffset.UtcNow;
        var exp = now.Add(_lifetime);
        var header = new Dictionary<string, object> { ["alg"] = "HS256", ["typ"] = "JWT" };
        var payload = new Dictionary<string, object>
        {
            ["iss"] = _issuer,
            ["aud"] = _audience,
            ["sub"] = candidateId.ToString(),
            [ClaimCandidateId] = candidateId.ToString(),
            [ClaimTenantId] = tenantId.ToString(),
            ["email"] = email,
            [ClaimType] = TypeValue,
            ["jti"] = Guid.NewGuid().ToString("N"),
            ["nbf"] = now.ToUnixTimeSeconds(),
            ["iat"] = now.ToUnixTimeSeconds(),
            ["exp"] = exp.ToUnixTimeSeconds()
        };
        string h = B64(JsonSerializer.SerializeToUtf8Bytes(header));
        string p = B64(JsonSerializer.SerializeToUtf8Bytes(payload));
        string s = B64(Sign($"{h}.{p}"));
        return ($"{h}.{p}.{s}", exp.UtcDateTime);
    }

    public CandidateIdentity? Validate(string token)
    {
        try
        {
            var parts = token.Split('.');
            if (parts.Length != 3) return null;
            var expected = Sign($"{parts[0]}.{parts[1]}");
            var given = UnB64(parts[2]);
            if (!CryptographicOperations.FixedTimeEquals(expected, given)) return null;

            using var headerDoc = JsonDocument.Parse(UnB64(parts[0]));
            if (headerDoc.RootElement.GetProperty("alg").GetString() != "HS256") return null;

            using var doc = JsonDocument.Parse(UnB64(parts[1]));
            var root = doc.RootElement;
            if (Str(root, "iss") != _issuer || Str(root, "aud") != _audience || Str(root, ClaimType) != TypeValue) return null;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (!root.TryGetProperty("exp", out var exp) || exp.GetInt64() < now - 30) return null;
            if (root.TryGetProperty("nbf", out var nbf) && nbf.GetInt64() > now + 30) return null;
            if (!int.TryParse(Str(root, ClaimCandidateId), out var cid) || !int.TryParse(Str(root, ClaimTenantId), out var tid)) return null;
            return new CandidateIdentity { CandidateId = cid, TenantId = tid, Email = Str(root, "email") ?? "" };
        }
        catch
        {
            return null;
        }
    }

    public string SignLink(string data) => B64(Sign("link:" + data))[..22];

    public bool VerifyLink(string data, string? signature) =>
        !string.IsNullOrEmpty(signature) && CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(SignLink(data)), Encoding.ASCII.GetBytes(signature));

    public static ClaimsPrincipal ToPrincipal(CandidateIdentity id, string scheme) =>
        new(new ClaimsIdentity(new[]
        {
            new Claim(ClaimCandidateId, id.CandidateId.ToString()),
            new Claim(ClaimTenantId, id.TenantId.ToString()),
            new Claim(ClaimTypes.Email, id.Email),
            new Claim(ClaimType, TypeValue)
        }, scheme));

    private byte[] Sign(string data)
    {
        using var hmac = new HMACSHA256(_key);
        return hmac.ComputeHash(Encoding.ASCII.GetBytes(data));
    }

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static string B64(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] UnB64(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4) { case 2: s += "=="; break; case 3: s += "="; break; }
        return Convert.FromBase64String(s);
    }
}
