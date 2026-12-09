namespace LoqaHR.Dtos.Settings
{
    /// <summary>One setting as the settings screen shows it.</summary>
    public class TenantSettingDto
    {
        public string Key { get; set; } = "";
        public string Group { get; set; } = "";

        /// <summary>Bool, Int, Text, Url, Select, TimeZone, Secret.</summary>
        public string Kind { get; set; } = "";

        /// <summary>The company's value, or the default when it has none. Always null for a secret.</summary>
        public string? Value { get; set; }
        public string Default { get; set; } = "";

        /// <summary>The company saved its own value (false = the default applies).</summary>
        public bool IsCustom { get; set; }

        /// <summary>Secrets only: a value is stored.</summary>
        public bool HasValue { get; set; }

        public int? Min { get; set; }
        public int? Max { get; set; }
        public int MaxLength { get; set; }
        public string[]? Options { get; set; }
        public bool CanGenerate { get; set; }
    }

    public class TenantSettingsDto
    {
        public List<string> Groups { get; set; } = new();
        public List<TenantSettingDto> Settings { get; set; } = new();
    }

    /// <summary>
    /// Changes to save. A key mapped to null (or listed in Reset) goes back to its default.
    /// A secret mapped to "" is left unchanged (the screen never has its value).
    /// </summary>
    public class SaveTenantSettingsDto
    {
        public Dictionary<string, string?> Values { get; set; } = new();
        public List<string> Reset { get; set; } = new();
    }

    public class SettingErrorDto
    {
        public string Key { get; set; } = "";
        public string Message { get; set; } = "";
    }
}
