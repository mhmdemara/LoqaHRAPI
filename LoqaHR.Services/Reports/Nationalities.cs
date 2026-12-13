namespace LoqaHR.Services.Reports
{
    /// <summary>
    /// Nationalities are kept as ISO 3166 alpha-2 codes (SA, EG…). Free text from hiring is mapped when
    /// it is a known name (Arabic or English), otherwise kept as written.
    /// </summary>
    public static class Nationalities
    {
        /// <summary>Codes offered by the screens (the most common in Saudi companies first).</summary>
        public static readonly string[] Common =
        {
            "SA", "EG", "IN", "PK", "BD", "PH", "YE", "SD", "JO", "SY", "LB", "NP", "LK", "ID", "ET", "KE", "UG",
            "MA", "TN", "DZ", "IQ", "PS", "TR", "AE", "KW", "BH", "QA", "OM", "US", "GB", "CA", "AU", "FR", "DE", "ZA", "NG", "MY", "CN",
        };

        public static readonly HashSet<string> Gcc = new() { "AE", "KW", "BH", "QA", "OM" };

        private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
        {
            ["saudi"] = "SA", ["saudi arabia"] = "SA", ["saudi arabian"] = "SA", ["ksa"] = "SA", ["sau"] = "SA",
            ["سعودي"] = "SA", ["سعودية"] = "SA", ["سعودي الجنسية"] = "SA", ["السعودية"] = "SA", ["المملكة العربية السعودية"] = "SA",
            ["egypt"] = "EG", ["egyptian"] = "EG", ["مصر"] = "EG", ["مصري"] = "EG", ["مصرية"] = "EG",
            ["india"] = "IN", ["indian"] = "IN", ["الهند"] = "IN", ["هندي"] = "IN",
            ["pakistan"] = "PK", ["pakistani"] = "PK", ["باكستان"] = "PK", ["باكستاني"] = "PK",
            ["bangladesh"] = "BD", ["bangladeshi"] = "BD", ["بنغلاديش"] = "BD", ["بنغلاديشي"] = "BD",
            ["philippines"] = "PH", ["filipino"] = "PH", ["الفلبين"] = "PH", ["فلبيني"] = "PH",
            ["yemen"] = "YE", ["yemeni"] = "YE", ["اليمن"] = "YE", ["يمني"] = "YE",
            ["sudan"] = "SD", ["sudanese"] = "SD", ["السودان"] = "SD", ["سوداني"] = "SD",
            ["jordan"] = "JO", ["jordanian"] = "JO", ["الأردن"] = "JO", ["أردني"] = "JO", ["اردني"] = "JO",
            ["syria"] = "SY", ["syrian"] = "SY", ["سوريا"] = "SY", ["سوري"] = "SY",
            ["lebanon"] = "LB", ["lebanese"] = "LB", ["لبنان"] = "LB", ["لبناني"] = "LB",
            ["nepal"] = "NP", ["nepali"] = "NP", ["nepalese"] = "NP", ["نيبال"] = "NP", ["نيبالي"] = "NP",
            ["sri lanka"] = "LK", ["sri lankan"] = "LK", ["سريلانكا"] = "LK", ["سريلانكي"] = "LK",
            ["indonesia"] = "ID", ["indonesian"] = "ID", ["إندونيسيا"] = "ID", ["اندونيسي"] = "ID",
            ["morocco"] = "MA", ["moroccan"] = "MA", ["المغرب"] = "MA", ["مغربي"] = "MA",
            ["tunisia"] = "TN", ["tunisian"] = "TN", ["تونس"] = "TN", ["تونسي"] = "TN",
            ["iraq"] = "IQ", ["iraqi"] = "IQ", ["العراق"] = "IQ", ["عراقي"] = "IQ",
            ["palestine"] = "PS", ["palestinian"] = "PS", ["فلسطين"] = "PS", ["فلسطيني"] = "PS",
            ["uae"] = "AE", ["emirati"] = "AE", ["الإمارات"] = "AE", ["إماراتي"] = "AE",
            ["kuwait"] = "KW", ["kuwaiti"] = "KW", ["الكويت"] = "KW", ["كويتي"] = "KW",
            ["bahrain"] = "BH", ["bahraini"] = "BH", ["البحرين"] = "BH", ["بحريني"] = "BH",
            ["qatar"] = "QA", ["qatari"] = "QA", ["قطر"] = "QA", ["قطري"] = "QA",
            ["oman"] = "OM", ["omani"] = "OM", ["عمان"] = "OM", ["عماني"] = "OM",
        };

        public static string? Normalize(string? value)
        {
            var v = value?.Trim();
            if (string.IsNullOrEmpty(v)) return null;
            if (v.Length == 2 && v.All(char.IsLetter)) return v.ToUpperInvariant();
            if (Names.TryGetValue(v, out var code)) return code;
            return v.Length > 60 ? v[..60] : v;
        }

        public static bool IsSaudi(string? nationality) => Normalize(nationality) == "SA";

        public static bool IsGcc(string? nationality) => Normalize(nationality) is { } c && Gcc.Contains(c);
    }
}
