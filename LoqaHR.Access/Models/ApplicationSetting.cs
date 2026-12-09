using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models;

/// <summary>
/// One setting of a company (key / value). The keys, their types and their default values are defined in code
/// (TenantSettingsCatalog); a row exists only when the company changed the default.
/// </summary>
public class ApplicationSetting : BaseModel
{
    [StringLength(100)]
    public string Key { get; set; }

    [StringLength(4000)]
    public string? Value { get; set; }

    private static readonly string[] SensitiveEndings = { "secret", "password", "token", "apikey", "headervalue" };

    /// <summary>Keys whose value is a secret: never returned to the screens, written as "***" in the audit log.</summary>
    public static bool IsSensitiveKey(string? key)
    {
        var k = (key ?? "").ToLowerInvariant();
        return SensitiveEndings.Any(k.EndsWith);
    }
}
