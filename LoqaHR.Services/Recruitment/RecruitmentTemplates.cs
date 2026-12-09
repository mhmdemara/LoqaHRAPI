using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Access.Dtos;
using LoqaHR.Dtos.Recruitment;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Recruitment;

/// <summary>Values of one message. Text values are HTML-encoded; "Html" values are built by the system (buttons, tables).</summary>
public sealed class MessageValues
{
    private readonly Dictionary<string, (string en, string ar, bool raw)> _v = new(StringComparer.OrdinalIgnoreCase);

    public MessageValues Set(string key, string? en, string? ar = null)
    {
        _v[key] = (en ?? "", ar ?? en ?? "", false);
        return this;
    }

    public MessageValues Html(string key, string en, string ar)
    {
        _v[key] = (en, ar, true);
        return this;
    }

    public string Get(string key, bool ar, bool forHtml)
    {
        if (!_v.TryGetValue(key, out var v)) return "";
        var s = ar ? v.ar : v.en;
        return v.raw || !forHtml ? (v.raw && !forHtml ? Regex.Replace(s, "<.*?>", "") : s) : RecruitmentMessaging.H(s);
    }

    public IEnumerable<string> Keys => _v.Keys;
}

/// <summary>Built-in bilingual texts of the recruitment e-mails sent to candidates / employees (HR can override them).</summary>
public static class RecruitmentTemplates
{
    public record Definition(string Key, string Audience, string[] Placeholders, string SubjectEn, string SubjectAr, string BodyEn, string BodyAr);

    public const string CandidateRejected = "CandidateRejected";
    public const string InterviewInvitation = "InterviewInvitation";
    public const string InterviewRescheduled = "InterviewRescheduled";
    public const string InterviewCancelled = "InterviewCancelled";
    public const string OfferSent = "OfferSent";
    public const string OfferWithdrawn = "OfferWithdrawn";
    public const string OfferAccepted = "OfferAccepted";
    public const string DocumentsRequested = "DocumentsRequested";
    public const string DocumentRejected = "DocumentRejected";
    public const string WelcomeEmployee = "WelcomeEmployee";
    public const string OnboardingTaskAssigned = "OnboardingTaskAssigned";
    public const string OnboardingTaskOverdue = "OnboardingTaskOverdue";
    public const string IntegrationFailed = "IntegrationFailed";

    private const string Dear = "<p>Dear {{CandidateName}},</p>";
    private const string DearAr = "<p>عزيزي/عزيزتي {{CandidateName}}،</p>";

    public static readonly Definition[] All =
    {
        new(CandidateRejected, "Candidate", new[] { "CandidateName", "JobTitle", "CompanyName", "PortalButtonHtml" },
            "Your application - {{JobTitle}}", "طلبك لوظيفة {{JobTitle}}",
            Dear + "<p>Thank you for your interest in the <b>{{JobTitle}}</b> position at {{CompanyName}} and for the time you gave us.</p><p>After careful review, we will not be moving forward with your application for this position. Your profile stays in our talent pool and we may contact you about future opportunities.</p><p>We wish you every success.</p>{{PortalButtonHtml}}",
            DearAr + "<p>نشكرك على اهتمامك بوظيفة <b>{{JobTitle}}</b> لدى {{CompanyName}} وعلى الوقت الذي منحتنا إياه.</p><p>بعد مراجعة دقيقة، لن نتمكن من استكمال طلبك لهذه الوظيفة. سيبقى ملفك ضمن قاعدة المواهب لدينا وقد نتواصل معك لفرص قادمة.</p><p>نتمنى لك كل التوفيق.</p>{{PortalButtonHtml}}"),
        new(InterviewInvitation, "Candidate", new[] { "CandidateName", "JobTitle", "CompanyName", "DetailsHtml", "Notes", "CalendarLinksHtml", "PortalButtonHtml" },
            "Interview invitation - {{JobTitle}}", "دعوة لمقابلة - {{JobTitle}}",
            Dear + "<p>We are pleased to invite you to an interview:</p>{{DetailsHtml}}<p>{{Notes}}</p>{{CalendarLinksHtml}}{{PortalButtonHtml}}",
            DearAr + "<p>يسعدنا دعوتك لإجراء مقابلة:</p>{{DetailsHtml}}<p>{{Notes}}</p>{{CalendarLinksHtml}}{{PortalButtonHtml}}"),
        new(InterviewRescheduled, "Candidate", new[] { "CandidateName", "JobTitle", "CompanyName", "DetailsHtml", "Notes", "CalendarLinksHtml", "PortalButtonHtml" },
            "Interview rescheduled - {{JobTitle}}", "تغيير موعد المقابلة - {{JobTitle}}",
            Dear + "<p>The date of your interview has changed:</p>{{DetailsHtml}}<p>{{Notes}}</p>{{CalendarLinksHtml}}{{PortalButtonHtml}}",
            DearAr + "<p>تم تغيير موعد مقابلتك إلى:</p>{{DetailsHtml}}<p>{{Notes}}</p>{{CalendarLinksHtml}}{{PortalButtonHtml}}"),
        new(InterviewCancelled, "Candidate", new[] { "CandidateName", "JobTitle", "CompanyName", "DetailsHtml", "PortalButtonHtml" },
            "Interview cancelled - {{JobTitle}}", "إلغاء المقابلة - {{JobTitle}}",
            Dear + "<p>Your interview has been cancelled. We will contact you if a new date is set.</p>{{DetailsHtml}}{{PortalButtonHtml}}",
            DearAr + "<p>تم إلغاء المقابلة، وسنتواصل معك في حالة تحديد موعد جديد.</p>{{DetailsHtml}}{{PortalButtonHtml}}"),
        new(OfferSent, "Candidate", new[] { "CandidateName", "JobTitle", "CompanyName", "OfferNumber", "ExpiryDate", "OfferButtonHtml" },
            "Job offer - {{JobTitle}}", "عرض عمل - {{JobTitle}}",
            Dear + "<p>Congratulations! We are pleased to send you our job offer for <b>{{JobTitle}}</b>. Sign in to the careers portal with your e-mail to read it and give your answer.</p><p>The offer is valid until {{ExpiryDate}}.</p>{{OfferButtonHtml}}",
            DearAr + "<p>تهانينا! يسعدنا إرسال عرض العمل الخاص بوظيفة <b>{{JobTitle}}</b>. سجّل الدخول إلى بوابة التوظيف ببريدك الإلكتروني لقراءته والرد عليه.</p><p>العرض ساري حتى {{ExpiryDate}}.</p>{{OfferButtonHtml}}"),
        new(OfferWithdrawn, "Candidate", new[] { "CandidateName", "JobTitle", "CompanyName", "OfferNumber" },
            "Job offer withdrawn - {{JobTitle}}", "سحب عرض العمل - {{JobTitle}}",
            Dear + "<p>We regret to inform you that our offer {{OfferNumber}} has been withdrawn.</p>",
            DearAr + "<p>نأسف لإبلاغك بسحب عرض العمل رقم {{OfferNumber}}.</p>"),
        new(OfferAccepted, "Candidate", new[] { "CandidateName", "JobTitle", "CompanyName", "OfferNumber", "AcceptedAt" },
            "Offer accepted - {{JobTitle}}", "تم قبول العرض - {{JobTitle}}",
            Dear + "<p>Thank you! Your acceptance of offer {{OfferNumber}} was recorded on {{AcceptedAt}}. HR will contact you about the next steps.</p>",
            DearAr + "<p>شكرًا لك! تم تسجيل قبولك للعرض رقم {{OfferNumber}} بتاريخ {{AcceptedAt}}، وسيتواصل معك فريق الموارد البشرية بخصوص الخطوات التالية.</p>"),
        new(DocumentsRequested, "Candidate", new[] { "CandidateName", "JobTitle", "CompanyName", "DocumentsListHtml", "PortalButtonHtml" },
            "Documents needed before joining - {{JobTitle}}", "المستندات المطلوبة قبل المباشرة - {{JobTitle}}",
            Dear + "<p>Welcome aboard! To prepare your employment file, please upload the following documents in the careers portal:</p>{{DocumentsListHtml}}{{PortalButtonHtml}}",
            DearAr + "<p>مرحبًا بك! لتجهيز ملف التعيين، يرجى رفع المستندات التالية من بوابة التوظيف:</p>{{DocumentsListHtml}}{{PortalButtonHtml}}"),
        new(DocumentRejected, "Candidate", new[] { "CandidateName", "JobTitle", "CompanyName", "DocumentName", "Reason", "PortalButtonHtml" },
            "Document needs your attention: {{DocumentName}}", "مستند يحتاج إلى تعديل: {{DocumentName}}",
            Dear + "<p>The document <b>{{DocumentName}}</b> could not be accepted:</p><p>{{Reason}}</p><p>Please upload it again in the careers portal.</p>{{PortalButtonHtml}}",
            DearAr + "<p>لم نتمكن من قبول المستند <b>{{DocumentName}}</b>:</p><p>{{Reason}}</p><p>يرجى رفعه مرة أخرى من بوابة التوظيف.</p>{{PortalButtonHtml}}"),
        new(WelcomeEmployee, "Candidate", new[] { "CandidateName", "JobTitle", "CompanyName", "JoiningDate", "EmployeeNumber", "PortalButtonHtml" },
            "Welcome to {{CompanyName}}", "مرحبًا بك في {{CompanyName}}",
            Dear + "<p>Your employment is confirmed. Your employee number is <b>{{EmployeeNumber}}</b> and your joining date is <b>{{JoiningDate}}</b>.</p><p>We look forward to working with you.</p>{{PortalButtonHtml}}",
            DearAr + "<p>تم تأكيد تعيينك. رقمك الوظيفي <b>{{EmployeeNumber}}</b> وتاريخ مباشرتك <b>{{JoiningDate}}</b>.</p><p>نتطلع للعمل معك.</p>{{PortalButtonHtml}}"),
        new(OnboardingTaskAssigned, "Employee", new[] { "EmployeeName", "JobTitle", "TaskName", "DueDate", "TasksButtonHtml" },
            "Onboarding task: {{TaskName}} ({{EmployeeName}})", "مهمة انضمام: {{TaskName}} ({{EmployeeName}})",
            "<p>A new employee joins: <b>{{EmployeeName}}</b> ({{JobTitle}}).</p><p>Your task: <b>{{TaskName}}</b>, due {{DueDate}}.</p>{{TasksButtonHtml}}",
            "<p>ينضم موظف جديد: <b>{{EmployeeName}}</b> ({{JobTitle}}).</p><p>مهمتك: <b>{{TaskName}}</b>، موعدها {{DueDate}}.</p>{{TasksButtonHtml}}"),
        new(OnboardingTaskOverdue, "Employee", new[] { "EmployeeName", "JobTitle", "TaskName", "DueDate", "TasksButtonHtml" },
            "Overdue onboarding task: {{TaskName}}", "مهمة انضمام متأخرة: {{TaskName}}",
            "<p>The onboarding task <b>{{TaskName}}</b> for {{EmployeeName}} was due on {{DueDate}}. Please complete it or update its status.</p>{{TasksButtonHtml}}",
            "<p>مهمة الانضمام <b>{{TaskName}}</b> الخاصة بـ {{EmployeeName}} كان موعدها {{DueDate}}. يرجى إنجازها أو تحديث حالتها.</p>{{TasksButtonHtml}}"),
        new(IntegrationFailed, "HR", new[] { "EmployeeName", "HireNumber", "Error", "ButtonHtml" },
            "Employee creation failed: {{EmployeeName}} ({{HireNumber}})", "فشل إنشاء الموظف: {{EmployeeName}} ({{HireNumber}})",
            "<p>The ERP could not create the employee <b>{{EmployeeName}}</b> ({{HireNumber}}).</p><p>{{Error}}</p>{{ButtonHtml}}",
            "<p>تعذر على نظام ERP إنشاء الموظف <b>{{EmployeeName}}</b> ({{HireNumber}}).</p><p>{{Error}}</p>{{ButtonHtml}}"),
    };

    public static Definition? Find(string key) => All.FirstOrDefault(d => d.Key.Equals(key, StringComparison.OrdinalIgnoreCase));

    public static string Render(string template, MessageValues v, bool ar, bool html = true) =>
        Regex.Replace(template ?? "", @"\{\{\s*(\w+)\s*\}\}", m => v.Get(m.Groups[1].Value, ar, html));

    /// <summary>Sample values for the preview of the template screen.</summary>
    public static MessageValues Sample() => new MessageValues()
        .Set("CandidateName", "Sara Ali", "سارة علي").Set("EmployeeName", "Sara Ali", "سارة علي").Set("JobTitle", "Senior Sales Representative")
        .Set("CompanyName", "Acme Co").Set("OfferNumber", "OFR-2026-0001").Set("ExpiryDate", "17/11/2026").Set("AcceptedAt", "10/11/2026 16:30")
        .Set("Notes", "Bring your national ID", "أحضر بطاقة الهوية").Set("DocumentName", "National ID", "الهوية الوطنية")
        .Set("Reason", "The copy is not readable", "الصورة غير واضحة").Set("JoiningDate", "10/12/2026").Set("EmployeeNumber", "E1045")
        .Set("TaskName", "Prepare the laptop", "تجهيز الجهاز").Set("DueDate", "09/12/2026").Set("HireNumber", "HIR-2026-0001").Set("Error", "Department code not found")
        .Html("DetailsHtml", RecruitmentMessaging.Rows(("Date & time", "Monday 12 November 2026, 11:30 AM"), ("Location / link", "Head office")),
              RecruitmentMessaging.Rows(("الموعد", "الاثنين 12 نوفمبر 2026 - 11:30 ص"), ("المكان / الرابط", "المقر الرئيسي")))
        .Html("DocumentsListHtml", "<ul><li>National ID</li><li>Bank details</li></ul>", "<ul><li>الهوية الوطنية</li><li>بيانات البنك</li></ul>")
        .Html("CalendarLinksHtml", "<p><a href=\"#\">Add to calendar</a></p>", "<p><a href=\"#\">إضافة إلى التقويم</a></p>")
        .Html("PortalButtonHtml", RecruitmentMessaging.Button("https://ess.example.com/careers", "My applications"), RecruitmentMessaging.Button("https://ess.example.com/careers", "طلباتي"))
        .Html("OfferButtonHtml", RecruitmentMessaging.Button("https://ess.example.com/careers", "View the offer"), RecruitmentMessaging.Button("https://ess.example.com/careers", "عرض العرض"))
        .Html("TasksButtonHtml", RecruitmentMessaging.Button("https://ess.example.com", "My onboarding tasks"), RecruitmentMessaging.Button("https://ess.example.com", "مهام الانضمام"))
        .Html("ButtonHtml", RecruitmentMessaging.Button("https://ess.example.com", "Open"), RecruitmentMessaging.Button("https://ess.example.com", "فتح"));
}

public partial class RecruitmentMessaging
{
    /// <summary>
    /// Sends the e-mail of an event: HR template of the company when there is one (inactive = not sent),
    /// otherwise the built-in text. Returns false when nothing was sent.
    /// </summary>
    public async Task<bool> SendEventAsync(AppDbContext db, int tenantId, string key, string? to, MessageValues values)
    {
        if (string.IsNullOrWhiteSpace(to)) return false;
        var def = RecruitmentTemplates.Find(key);
        if (def == null) return false;
        var row = await db.RecruitmentMessageTemplates.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.TenantId == tenantId && t.EventKey == key);
        if (row != null && !row.IsActive) return false;
        string se = row?.SubjectEn ?? def.SubjectEn, sa = row?.SubjectAr ?? def.SubjectAr, be = row?.BodyEn ?? def.BodyEn, ba = row?.BodyAr ?? def.BodyAr;
        if (string.IsNullOrWhiteSpace(values.Get("CompanyName", false, false)))
        {
            var company = await db.Tenants.IgnoreQueryFilters().Where(t => t.Id == tenantId).Select(t => t.Name).FirstOrDefaultAsync();
            values.Set("CompanyName", company);
        }
        return await SendAsync(to,
            RecruitmentTemplates.Render(se, values, false, html: false), RecruitmentTemplates.Render(sa, values, true, html: false),
            RecruitmentTemplates.Render(be, values, false), RecruitmentTemplates.Render(ba, values, true));
    }

    /// <summary>Generic "no" e-mail to the candidate (the internal reason is never sent).</summary>
    public async Task<bool> CandidateRejectedAsync(AppDbContext db, JobApplicationModel a)
    {
        var c = await db.Candidates.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == a.CandidateId);
        if (c == null || c.IsAnonymized) return false;
        var job = await db.JobOpenings.IgnoreQueryFilters().Where(o => o.Id == a.JobOpeningId).Select(o => new { o.Title, o.TitleAr }).FirstOrDefaultAsync();
        var code = (await db.Tenants.IgnoreQueryFilters().Where(t => t.Id == a.TenantId).Select(t => t.NormalizedName).FirstOrDefaultAsync() ?? "").ToLowerInvariant();
        var url = PortalUrl(code, "applications", a.TenantId);
        return await SendEventAsync(db, a.TenantId, RecruitmentTemplates.CandidateRejected, c.Email, new MessageValues()
            .Set("CandidateName", c.FullName).Set("JobTitle", job?.Title, job?.TitleAr ?? job?.Title)
            .Html("PortalButtonHtml", Button(url, "My applications"), Button(url, "طلباتي")));
    }
}

/// <summary>HR screen of the e-mail templates.</summary>
public interface IMessageTemplateRepo
{
    Task<ResponseDTO> GetAll();
    Task<ResponseDTO> Save(int userId, MessageTemplateDto m);
    Task<ResponseDTO> Reset(int userId, string key);
    ResponseDTO Preview(MessageTemplateDto m);
}

public class MessageTemplateRepo : IMessageTemplateRepo
{
    private readonly RecruitmentCore _core;
    private AppDbContext _db => _core.Db;

    public MessageTemplateRepo(RecruitmentCore core) => _core = core;

    public async Task<ResponseDTO> GetAll()
    {
        var rows = await _db.RecruitmentMessageTemplates.ToListAsync();
        var list = RecruitmentTemplates.All.Select(d =>
        {
            var r = rows.FirstOrDefault(x => x.EventKey == d.Key);
            return new MessageTemplateDto
            {
                EventKey = d.Key, Audience = d.Audience, Placeholders = d.Placeholders.ToList(), IsCustom = r != null, IsActive = r?.IsActive ?? true,
                SubjectEn = r?.SubjectEn ?? d.SubjectEn, SubjectAr = r?.SubjectAr ?? d.SubjectAr, BodyEn = r?.BodyEn ?? d.BodyEn, BodyAr = r?.BodyAr ?? d.BodyAr
            };
        }).ToList();
        return ResponseDTO.Succeeded("Done", list);
    }

    public async Task<ResponseDTO> Save(int userId, MessageTemplateDto m)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR changes the message templates");
        var def = RecruitmentTemplates.Find(m.EventKey ?? "");
        if (def == null) return ResponseDTO.Error("Unknown message");
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(m.SubjectEn) || string.IsNullOrWhiteSpace(m.SubjectAr)) errors.Add("The subject is required in both languages");
        if (string.IsNullOrWhiteSpace(m.BodyEn) || string.IsNullOrWhiteSpace(m.BodyAr)) errors.Add("The text is required in both languages");
        var used = Regex.Matches($"{m.SubjectEn} {m.SubjectAr} {m.BodyEn} {m.BodyAr}", @"\{\{\s*(\w+)\s*\}\}").Select(x => x.Groups[1].Value).Distinct();
        var unknown = used.Where(u => !def.Placeholders.Contains(u, StringComparer.OrdinalIgnoreCase)).ToList();
        if (unknown.Count > 0) errors.Add("Unknown placeholders: " + string.Join(", ", unknown));
        if (errors.Count > 0) return ResponseDTO.ErrorData("Invalid template", errors);

        var r = await _db.RecruitmentMessageTemplates.FirstOrDefaultAsync(x => x.EventKey == def.Key);
        bool isNew = r == null;
        if (r == null)
        {
            r = new RecruitmentMessageTemplateModel { EventKey = def.Key, CreatedBy = userId, CreatedAt = DateTime.UtcNow };
            _db.RecruitmentMessageTemplates.Add(r);
        }
        r.SubjectEn = RecruitmentCore.Trim(m.SubjectEn, 250)!;
        r.SubjectAr = RecruitmentCore.Trim(m.SubjectAr, 250)!;
        r.BodyEn = OfferLetter.Clean(m.BodyEn);
        r.BodyAr = OfferLetter.Clean(m.BodyAr);
        r.IsActive = m.IsActive;
        r.UpdatedBy = userId;
        r.UpdatedAt = DateTime.UtcNow;
        _core.Audit(LoqaHR.Access.Enum.RecruitmentEntity.Setup, 0, isNew ? "MessageTemplateCreated" : "MessageTemplateUpdated", userId, details: def.Key + (m.IsActive ? "" : " (off)"));
        await _db.SaveChangesAsync();
        return ResponseDTO.Succeeded("Saved");
    }

    public async Task<ResponseDTO> Reset(int userId, string key)
    {
        var scope = await _core.ScopeAsync(userId);
        if (!scope.IsHrAdmin) return ResponseDTO.Error("Only HR changes the message templates");
        var r = await _db.RecruitmentMessageTemplates.FirstOrDefaultAsync(x => x.EventKey == key);
        if (r != null)
        {
            _db.RecruitmentMessageTemplates.Remove(r);
            _core.Audit(LoqaHR.Access.Enum.RecruitmentEntity.Setup, 0, "MessageTemplateReset", userId, details: key);
            await _db.SaveChangesAsync();
        }
        return ResponseDTO.Succeeded("Back to the built-in text");
    }

    public ResponseDTO Preview(MessageTemplateDto m)
    {
        var v = RecruitmentTemplates.Sample();
        return ResponseDTO.Succeeded("Done", new
        {
            SubjectEn = RecruitmentTemplates.Render(m.SubjectEn, v, false, false), SubjectAr = RecruitmentTemplates.Render(m.SubjectAr, v, true, false),
            BodyEn = RecruitmentTemplates.Render(OfferLetter.Clean(m.BodyEn), v, false), BodyAr = RecruitmentTemplates.Render(OfferLetter.Clean(m.BodyAr), v, true)
        });
    }
}
