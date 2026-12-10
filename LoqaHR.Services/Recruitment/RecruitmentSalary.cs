using System.Globalization;
using System.Net;
using System.Text;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models.EmployeeRecords;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Dtos.Employee;
using LoqaHR.Dtos.Recruitment;
using LoqaHR.Services.Employee;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

/// <summary>
/// Salary lines of job offers and hiring records, by salary code like the employee contracts. The lines are the
/// source of truth; the fixed columns (basic, housing, transportation, other, gross) are kept as their totals so
/// letters, reports, the careers portal and the ERP payload keep working:
/// basic = the basic code, housing = code HOUSING, transportation = code TRANSPORT, other = every other code.
/// </summary>
public static class RecruitmentSalary
{
    public const string HousingCode = "HOUSING";
    public const string TransportCode = "TRANSPORT";
    public const string OtherCode = "OTHER";

    public readonly record struct Totals(decimal Basic, decimal Housing, decimal Transportation, decimal Other)
    {
        public decimal Gross => Basic + Housing + Transportation + Other;
    }

    public static Totals Sum(IEnumerable<RecruitmentSalaryLineModel> lines)
    {
        decimal b = 0, h = 0, t = 0, o = 0;
        foreach (var l in lines)
        {
            if (l.IsBasic) b += l.Amount;
            else if (string.Equals(l.Code, HousingCode, StringComparison.OrdinalIgnoreCase)) h += l.Amount;
            else if (string.Equals(l.Code, TransportCode, StringComparison.OrdinalIgnoreCase)) t += l.Amount;
            else o += l.Amount;
        }
        return new Totals(b, h, t, o);
    }

    public static void Apply(JobOfferVersionModel v, IEnumerable<RecruitmentSalaryLineModel> lines)
    {
        var s = Sum(lines);
        v.BasicSalary = s.Basic;
        v.HousingAllowance = s.Housing;
        v.TransportationAllowance = s.Transportation;
        v.OtherAllowances = s.Other;
    }

    public static void Apply(HiringRecordModel h, IEnumerable<RecruitmentSalaryLineModel> lines)
    {
        var s = Sum(lines);
        h.BasicSalary = s.Basic;
        h.HousingAllowance = s.Housing;
        h.TransportationAllowance = s.Transportation;
        h.OtherAllowances = s.Other;
    }

    /// <summary>
    /// Lines from the screen. Codes must exist and be active (or already on this offer), once each, amounts
    /// 0 &lt; x ≤ 10M with 2 decimals, and one basic line.
    /// </summary>
    public static async Task<List<RecruitmentSalaryLineModel>> BuildAsync(AppDbContext db, int tenantId, List<SalaryLineInput> input,
        ICollection<int> keepCodes, List<string> errors)
    {
        var result = new List<RecruitmentSalaryLineModel>();
        if (input.Count > 50) { errors.Add("At most 50 salary lines"); return result; }
        var ids = input.Select(i => i.SalaryCodeId).Distinct().ToList();
        var codes = await db.SalaryCodes.AsNoTracking().Where(c => ids.Contains(c.Id)).ToDictionaryAsync(c => c.Id);
        if (input.Count != ids.Count) errors.Add("Each salary code can be used once");
        foreach (var i in input)
        {
            if (!codes.TryGetValue(i.SalaryCodeId, out var code)) { errors.Add("Salary code not found"); continue; }
            if (!code.IsActive && !keepCodes.Contains(code.Id)) errors.Add($"Salary code {code.Code} is inactive");
            if (i.Amount <= 0 || i.Amount > 10_000_000) errors.Add($"The amount of {code.Name} must be more than 0 and at most 10,000,000");
            if (decimal.Round(i.Amount, 2) != i.Amount) errors.Add($"The amount of {code.Name} can have at most 2 decimals");
            if (result.All(r => r.SalaryCodeId != i.SalaryCodeId)) result.Add(Line(code, i.Amount, tenantId));
        }
        if (!codes.Values.Any(c => c.IsBasic))
        {
            var basic = await db.SalaryCodes.AsNoTracking().Where(c => c.IsBasic).Select(c => c.Name).FirstOrDefaultAsync();
            errors.Add(basic == null ? "Set one salary code as the basic salary first (salary codes setup)" : $"The salary details must include the basic salary ({basic})");
        }
        return result;
    }

    /// <summary>Lines from fixed amounts (older clients, new offers and the one-time move of existing data).</summary>
    public static async Task<List<RecruitmentSalaryLineModel>> FromAmountsAsync(AppDbContext db, int tenantId, decimal basic, decimal housing, decimal transportation, decimal other)
    {
        await SalaryCodeRepo.EnsureDefaultsAsync(db, tenantId);
        var codes = await db.SalaryCodes.IgnoreQueryFilters().AsNoTracking().Where(c => c.TenantId == tenantId).ToListAsync();
        var result = new List<RecruitmentSalaryLineModel>();
        void add(SalaryCodeModel? code, decimal amount)
        {
            if (code == null || amount <= 0) return;
            var same = result.FirstOrDefault(l => l.SalaryCodeId == code.Id);
            if (same != null) same.Amount += amount;
            else result.Add(Line(code, amount, tenantId));
        }
        var basicCode = codes.FirstOrDefault(c => c.IsBasic);
        SalaryCodeModel? byCode(string code) => codes.FirstOrDefault(c => string.Equals(c.Code, code, StringComparison.OrdinalIgnoreCase));
        add(basicCode, basic);
        add(byCode(HousingCode) ?? byCode(OtherCode), housing);
        add(byCode(TransportCode) ?? byCode(OtherCode), transportation);
        add(byCode(OtherCode) ?? codes.FirstOrDefault(c => !c.IsBasic), other);
        return result;
    }

    public static RecruitmentSalaryLineModel Line(SalaryCodeModel code, decimal amount, int tenantId) => new()
    {
        SalaryCodeId = code.Id, Code = code.Code, Name = code.Name, IsBasic = code.IsBasic, SortOrder = code.SortOrder, Amount = amount,
        TenantId = tenantId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
    };

    public static RecruitmentSalaryLineModel Copy(RecruitmentSalaryLineModel l) => new()
    {
        SalaryCodeId = l.SalaryCodeId, Code = l.Code, Name = l.Name, IsBasic = l.IsBasic, SortOrder = l.SortOrder, Amount = l.Amount,
        TenantId = l.TenantId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
    };

    public static IEnumerable<RecruitmentSalaryLineModel> Ordered(IEnumerable<RecruitmentSalaryLineModel> lines) =>
        lines.OrderByDescending(l => l.IsBasic).ThenBy(l => l.SortOrder).ThenBy(l => l.Code);

    public static Task<List<RecruitmentSalaryLineModel>> OfVersionAsync(AppDbContext db, int versionId) =>
        db.RecruitmentSalaryLines.IgnoreQueryFilters().Where(l => l.OfferVersionId == versionId).ToListAsync();

    public static Task<List<RecruitmentSalaryLineModel>> OfHireAsync(AppDbContext db, int hiringRecordId) =>
        db.RecruitmentSalaryLines.IgnoreQueryFilters().Where(l => l.HiringRecordId == hiringRecordId).ToListAsync();

    public static List<SalaryLineDto> ToDtos(IEnumerable<RecruitmentSalaryLineModel> lines) =>
        Ordered(lines).Select(l => new SalaryLineDto { SalaryCodeId = l.SalaryCodeId, Code = l.Code, Name = l.Name, IsBasic = l.IsBasic, Amount = l.Amount }).ToList();

    public static List<ErpSalaryLineDto> ToErp(IEnumerable<RecruitmentSalaryLineModel> lines) =>
        Ordered(lines).Select(l => new ErpSalaryLineDto { Code = l.Code, Name = l.Name, IsBasic = l.IsBasic, Amount = l.Amount }).ToList();

    /// <summary>{{SalaryTable}} of the offer letter: one row per line and the total (values encoded).</summary>
    public static string HtmlTable(IEnumerable<RecruitmentSalaryLineModel> lines, bool ar)
    {
        var list = Ordered(lines).ToList();
        if (list.Count == 0) return "";
        var ci = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.Append("<table class=\"salary-table\">");
        sb.Append("<tr><th>").Append(ar ? "البند" : "Item").Append("</th><th>").Append(ar ? "المبلغ الشهري" : "Monthly amount").Append("</th></tr>");
        foreach (var l in list)
            sb.Append("<tr><td>").Append(WebUtility.HtmlEncode(l.Name)).Append("</td><td>").Append(l.Amount.ToString("#,0.##", ci)).Append("</td></tr>");
        sb.Append("<tr><td><b>").Append(ar ? "إجمالي الراتب الشهري" : "Gross monthly salary").Append("</b></td><td><b>")
          .Append(list.Sum(l => l.Amount).ToString("#,0.##", ci)).Append("</b></td></tr>");
        sb.Append("</table>");
        return sb.ToString();
    }
}
