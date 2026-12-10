using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

/// <summary>
/// Offer letter = template HTML with {{Placeholders}} (values are HTML-encoded).
/// The letter of an approved version is kept as a snapshot (LetterHtmlEn / LetterHtmlAr).
/// </summary>
public static class OfferLetter
{
    public static readonly string[] Placeholders =
    {
        "CompanyName", "OfferNumber", "OfferDate", "CandidateName", "JobTitle", "Department", "Branch", "Grade", "ReportingManager",
        "EmploymentType", "WorkLocation", "JoiningDate", "BasicSalary", "HousingAllowance", "TransportationAllowance", "OtherAllowances",
        "GrossSalary", "Benefits", "ProbationMonths", "ContractDurationMonths", "WorkingHours", "ExpiryDate", "Version",
        "SalaryTable"
    };

    /// <summary>Placeholders whose value is HTML made here (not encoded).</summary>
    private static readonly HashSet<string> Html = new(StringComparer.OrdinalIgnoreCase) { "SalaryTable" };

    public const string DefaultEn = @"<h2 style=""text-align:center"">Job Offer</h2>
<p><b>{{CompanyName}}</b><br>Offer {{OfferNumber}} - {{OfferDate}}</p>
<p>Dear {{CandidateName}},</p>
<p>We are pleased to offer you the position of <b>{{JobTitle}}</b> in the {{Department}} department, reporting to {{ReportingManager}}.</p>
<table>
<tr><td>Employment type</td><td>{{EmploymentType}}</td></tr>
<tr><td>Work location</td><td>{{WorkLocation}}</td></tr>
<tr><td>Joining date</td><td>{{JoiningDate}}</td></tr>
<tr><td>Probation period</td><td>{{ProbationMonths}} months</td></tr>
<tr><td>Contract duration</td><td>{{ContractDurationMonths}} months</td></tr>
<tr><td>Working hours</td><td>{{WorkingHours}}</td></tr>
</table>
<p><b>Monthly salary</b></p>
{{SalaryTable}}
<p>Benefits: {{Benefits}}</p>
<p>This offer is valid until <b>{{ExpiryDate}}</b>. Please accept or decline it on the careers portal.</p>
<p>We look forward to welcoming you.<br>Human Resources</p>";

    public const string DefaultAr = @"<h2 style=""text-align:center"">عرض عمل</h2>
<p><b>{{CompanyName}}</b><br>العرض رقم {{OfferNumber}} - {{OfferDate}}</p>
<p>السيد/السيدة {{CandidateName}}،</p>
<p>يسعدنا أن نعرض عليكم وظيفة <b>{{JobTitle}}</b> في إدارة {{Department}}، على أن تكون التبعية لـ {{ReportingManager}}.</p>
<table>
<tr><td>نوع التوظيف</td><td>{{EmploymentType}}</td></tr>
<tr><td>مكان العمل</td><td>{{WorkLocation}}</td></tr>
<tr><td>تاريخ المباشرة</td><td>{{JoiningDate}}</td></tr>
<tr><td>فترة التجربة</td><td>{{ProbationMonths}} شهر</td></tr>
<tr><td>مدة العقد</td><td>{{ContractDurationMonths}} شهر</td></tr>
<tr><td>ساعات العمل</td><td>{{WorkingHours}}</td></tr>
</table>
<p><b>الراتب الشهري</b></p>
{{SalaryTable}}
<p>المزايا: {{Benefits}}</p>
<p>هذا العرض ساري حتى <b>{{ExpiryDate}}</b>. يرجى قبوله أو رفضه من خلال بوابة التوظيف.</p>
<p>نتطلع لانضمامكم إلينا.<br>إدارة الموارد البشرية</p>";

    private static readonly Dictionary<EmploymentType, (string en, string ar)> Employment = new()
    {
        [EmploymentType.FullTime] = ("Full time", "دوام كامل"),
        [EmploymentType.PartTime] = ("Part time", "دوام جزئي"),
        [EmploymentType.Temporary] = ("Temporary", "مؤقت"),
        [EmploymentType.Contract] = ("Fixed-term contract", "عقد محدد المدة"),
        [EmploymentType.Internship] = ("Internship", "تدريب"),
    };

    public static async Task<OfferTemplateModel> EnsureDefaultTemplateAsync(AppDbContext db, int tenantId)
    {
        var t = await db.OfferTemplates.IgnoreQueryFilters().Where(x => x.TenantId == tenantId && x.IsActive)
            .OrderByDescending(x => x.IsDefault).ThenBy(x => x.Id).FirstOrDefaultAsync();
        if (t != null) return t;
        t = new OfferTemplateModel { Name = "Standard offer", BodyEn = DefaultEn, BodyAr = DefaultAr, IsDefault = true, IsActive = true, TenantId = tenantId, CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow };
        db.OfferTemplates.Add(t);
        await db.SaveChangesAsync();
        return t;
    }

    /// <summary>Renders both languages for a version (preview or snapshot at approval).</summary>
    public static async Task<(string en, string ar)> RenderAsync(AppDbContext db, JobOfferModel offer, JobOfferVersionModel v)
    {
        var t = offer.TemplateId.HasValue ? await db.OfferTemplates.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == offer.TemplateId && x.TenantId == offer.TenantId) : null;
        t ??= await EnsureDefaultTemplateAsync(db, offer.TenantId);
        var cand = await db.Candidates.IgnoreQueryFilters().Where(c => c.Id == offer.CandidateId).Select(c => c.FullName).FirstOrDefaultAsync();
        var company = await db.Tenants.IgnoreQueryFilters().Where(x => x.Id == offer.TenantId).Select(x => x.Name).FirstOrDefaultAsync();
        var branch = v.BranchId.HasValue ? await db.Branches.IgnoreQueryFilters().Where(b => b.Id == v.BranchId).Select(b => b.Name).FirstOrDefaultAsync() : null;
        string? manager = null;
        if (v.ReportingManagerId.HasValue)
        {
            var u = await db.Users.IgnoreQueryFilters().Where(x => x.Id == v.ReportingManagerId).Select(x => new { x.FirstName, x.LastName }).FirstOrDefaultAsync();
            manager = u == null ? null : (!string.IsNullOrWhiteSpace(u.LastName) ? u.LastName : u.FirstName);
        }
        var lines = v.Id == 0 ? new List<RecruitmentSalaryLineModel>() : await RecruitmentSalary.OfVersionAsync(db, v.Id);
        if (lines.Count == 0)
            lines = await RecruitmentSalary.FromAmountsAsync(db, offer.TenantId, v.BasicSalary, v.HousingAllowance, v.TransportationAllowance, v.OtherAllowances);
        var en = Values(offer, v, cand, company, branch, manager, false);
        en["SalaryTable"] = RecruitmentSalary.HtmlTable(lines, false);
        var ar = Values(offer, v, cand, company, branch, manager, true);
        ar["SalaryTable"] = RecruitmentSalary.HtmlTable(lines, true);
        return (Render(t.BodyEn, en), Render(t.BodyAr, ar));
    }

    public static Dictionary<string, string> Values(JobOfferModel o, JobOfferVersionModel v, string? cand, string? company, string? branch, string? manager, bool ar)
    {
        var ci = CultureInfo.InvariantCulture;
        string money(decimal d) => d.ToString("#,0.##", ci);
        string date(DateTime? d) => d?.ToString("dd/MM/yyyy", ci) ?? "-";
        var emp = Employment.TryGetValue(v.EmploymentType, out var e) ? (ar ? e.ar : e.en) : v.EmploymentType.ToString();
        return new Dictionary<string, string>
        {
            ["CompanyName"] = company ?? "",
            ["OfferNumber"] = o.OfferNumber,
            ["OfferDate"] = date(v.ApprovedAt ?? DateTime.UtcNow),
            ["CandidateName"] = cand ?? "",
            ["JobTitle"] = v.JobTitle,
            ["Department"] = v.DepartmentCode,
            ["Branch"] = branch ?? "-",
            ["Grade"] = v.Grade ?? "-",
            ["ReportingManager"] = manager ?? "-",
            ["EmploymentType"] = emp,
            ["WorkLocation"] = v.WorkLocation ?? "-",
            ["JoiningDate"] = date(v.JoiningDate),
            ["BasicSalary"] = money(v.BasicSalary),
            ["HousingAllowance"] = money(v.HousingAllowance),
            ["TransportationAllowance"] = money(v.TransportationAllowance),
            ["OtherAllowances"] = money(v.OtherAllowances),
            ["GrossSalary"] = money(v.GrossSalary),
            ["Benefits"] = v.Benefits ?? "-",
            ["ProbationMonths"] = v.ProbationMonths?.ToString(ci) ?? "-",
            ["ContractDurationMonths"] = v.ContractDurationMonths?.ToString(ci) ?? "-",
            ["WorkingHours"] = v.WorkingHours ?? "-",
            ["ExpiryDate"] = date(v.ExpiryDate),
            ["Version"] = v.VersionNo.ToString(ci),
        };
    }

    /// <summary>Replaces {{Name}}; values are encoded, unknown placeholders are left empty.</summary>
    public static string Render(string template, Dictionary<string, string> values) =>
        Regex.Replace(template ?? "", @"\{\{\s*([A-Za-z]+)\s*\}\}", m =>
            !values.TryGetValue(m.Groups[1].Value, out var v) ? ""
            : Html.Contains(m.Groups[1].Value) ? v
            : WebUtility.HtmlEncode(v).Replace("\n", "<br>"));

    /// <summary>Template bodies are written by HR: scripts / event handlers / iframes are removed before saving.</summary>
    public static string Clean(string? html)
    {
        var s = html ?? "";
        s = Regex.Replace(s, @"<\s*(script|style|iframe|object|embed|link|meta|form|input|button)[^>]*>.*?<\s*/\s*\1\s*>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        s = Regex.Replace(s, @"<\s*(script|style|iframe|object|embed|link|meta|form|input|button)[^>]*/?>", "", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"\son\w+\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)", "", RegexOptions.IgnoreCase);
        s = Regex.Replace(s, @"(href|src)\s*=\s*([""'])\s*javascript:[^""']*\2", "$1=\"#\"", RegexOptions.IgnoreCase);
        return s;
    }
}
