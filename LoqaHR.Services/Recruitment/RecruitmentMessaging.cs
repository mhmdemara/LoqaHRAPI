using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Recruitment;
using LoqaHR.Services.EmailSender;
using LoqaHR.Services.Settings;
using Microsoft.Extensions.Logging;

namespace LoqaHR.Services.Recruitment;

/// <summary>The recruitment settings of one company, read from its settings (see TenantSettingsCatalog).</summary>
public class RecruitmentSettings
{
    /// <summary>Time zone used in e-mails (Windows or IANA id, e.g. "Arab Standard Time" / "Asia/Riyadh"). Default UTC.</summary>
    public string? TimeZone { get; set; }

    /// <summary>Address of the Angular site, used in the links of the e-mails (e.g. https://ess.company.com).</summary>
    public string? PortalBaseUrl { get; set; }

    /// <summary>Address of the API ending with /api/v1 (calendar links). Example: https://essapi.company.com/api/v1</summary>
    public string? ApiBaseUrl { get; set; }

    /// <summary>HRMS / ERP integration of the new hires (section 14).</summary>
    public ErpSettings Erp { get; set; } = new();

    /// <summary>Days after the due date before an overdue onboarding task is escalated to HR / the manager.</summary>
    public int OnboardingEscalationDays { get; set; } = 2;

    /// <summary>Candidates without activity for this many months can be anonymized (talent pool retention).</summary>
    public int RetentionMonths { get; set; } = 24;

    /// <summary>Target days per application stage (Recruitment SLA report).</summary>
    public Dictionary<string, int> SlaDays { get; set; } = new();

    public TimeZoneInfo Zone()
    {
        if (string.IsNullOrWhiteSpace(TimeZone)) return TimeZoneInfo.Utc;
        try { return TimeZoneInfo.FindSystemTimeZoneById(TimeZone); } catch { return TimeZoneInfo.Utc; }
    }

    /// <summary>Builds the recruitment settings from a company's settings (defaults where it has none).</summary>
    public static RecruitmentSettings From(TenantSettingsSnapshot s)
    {
        return new RecruitmentSettings
        {
            TimeZone = s.OptionalString(TenantSettingsCatalog.Keys.TimeZone),
            PortalBaseUrl = s.OptionalString(TenantSettingsCatalog.Keys.WebUrl),
            ApiBaseUrl = s.OptionalString(TenantSettingsCatalog.Keys.ApiBaseUrl),
            OnboardingEscalationDays = s.Int(TenantSettingsCatalog.Keys.OnboardingEscalationDays),
            RetentionMonths = s.Int(TenantSettingsCatalog.Keys.RetentionMonths),
            SlaDays = TenantSettingsCatalog.DefaultStageSla.Keys.ToDictionary(st => st.ToString(), st => s.Int(TenantSettingsCatalog.Keys.StageSla(st))),
            Erp = new ErpSettings
            {
                Mode = s.String(TenantSettingsCatalog.Keys.HiresMode),
                PushUrl = s.OptionalString(TenantSettingsCatalog.Keys.HiresPushUrl),
                AuthHeaderName = s.OptionalString(TenantSettingsCatalog.Keys.HiresAuthHeaderName),
                AuthHeaderValue = s.OptionalString(TenantSettingsCatalog.Keys.HiresAuthHeaderValue),
                MaxAttempts = s.Int(TenantSettingsCatalog.Keys.HiresMaxAttempts),
                TimeoutSeconds = s.Int(TenantSettingsCatalog.Keys.HiresTimeoutSeconds),
            },
        };
    }
}

public class ErpSettings
{
    /// <summary>None (HR types the employee number) | Pull (the ERP reads the ready hires) | Push (ESS sends them) | Both.</summary>
    public string Mode { get; set; } = "None";

    /// <summary>Push: ERP endpoint that creates the employee (POST JSON, header Idempotency-Key).</summary>
    public string? PushUrl { get; set; }

    /// <summary>Push: authentication header, e.g. "Authorization" = "Bearer xxx" or "X-Api-Key" = "xxx".</summary>
    public string? AuthHeaderName { get; set; }
    public string? AuthHeaderValue { get; set; }

    public int MaxAttempts { get; set; } = 6;
    public int TimeoutSeconds { get; set; } = 30;

    public bool PullEnabled => Mode.Equals("Pull", StringComparison.OrdinalIgnoreCase) || Mode.Equals("Both", StringComparison.OrdinalIgnoreCase);
    public bool PushEnabled => (Mode.Equals("Push", StringComparison.OrdinalIgnoreCase) || Mode.Equals("Both", StringComparison.OrdinalIgnoreCase)) && !string.IsNullOrWhiteSpace(PushUrl);
}

/// <summary>
/// E-mails of the recruitment module (bilingual: Arabic + English in the same message, the candidate's
/// language is unknown) and calendar files (.ics). Uses the existing IAppEmailSender.
/// </summary>
public partial class RecruitmentMessaging
{
    private readonly IAppEmailSender _email;
    private readonly ITenantSettings _tenantSettings;
    private readonly ICandidateTokenService _tokens;
    private readonly ILogger<RecruitmentMessaging>? _logger;
    private int? _tenantOverride;

    public RecruitmentMessaging(IAppEmailSender email, ITenantSettings tenantSettings, ICandidateTokenService tokens, ILogger<RecruitmentMessaging>? logger = null)
    {
        _email = email;
        _tenantSettings = tenantSettings;
        _tokens = tokens;
        _logger = logger;
    }

    /// <summary>The settings of the current company, or of the company set by <see cref="ForTenant"/>.</summary>
    public RecruitmentSettings Settings => RecruitmentSettings.From(
        _tenantOverride is int t ? _tenantSettings.For(t) : _tenantSettings.Current);

    /// <summary>
    /// Jobs that work across companies: until the returned scope is disposed, <see cref="Settings"/> and the links
    /// of the e-mails use the settings of <paramref name="tenantId"/>.
    /// </summary>
    public IDisposable ForTenant(int tenantId)
    {
        var previous = _tenantOverride;
        _tenantOverride = tenantId;
        return new Restore(() => _tenantOverride = previous);
    }

    private sealed class Restore : IDisposable
    {
        private Action? _undo;
        public Restore(Action undo) => _undo = undo;
        public void Dispose() { _undo?.Invoke(); _undo = null; }
    }

    /// <summary>The settings of <paramref name="tenantId"/> when given (candidate / anonymous calls), else <see cref="Settings"/>.</summary>
    private RecruitmentSettings SettingsOf(int? tenantId) =>
        tenantId is int t && t > 0 && _tenantOverride == null ? RecruitmentSettings.From(_tenantSettings.For(t)) : Settings;

    // ------------------------------------------------------------------ helpers

    public string LocalTime(DateTime utc, bool ar, int? tenantId = null)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), SettingsOf(tenantId).Zone());
        var culture = ar ? new CultureInfo("ar-EG") : new CultureInfo("en-GB");
        return local.ToString(ar ? "dddd d MMMM yyyy - h:mm tt" : "dddd d MMMM yyyy, h:mm tt", culture);
    }

    public string? PortalUrl(string companyCode, string path, int? tenantId = null)
    {
        var baseUrl = SettingsOf(tenantId).PortalBaseUrl;
        return string.IsNullOrWhiteSpace(baseUrl) ? null : $"{baseUrl.TrimEnd('/')}/careers/{companyCode}/{path.TrimStart('/')}";
    }

    public string? AppUrl(string path, int? tenantId = null)
    {
        var baseUrl = SettingsOf(tenantId).PortalBaseUrl;
        return string.IsNullOrWhiteSpace(baseUrl) ? null : $"{baseUrl.TrimEnd('/')}/{path.TrimStart('/')}";
    }

    /// <summary>Signed public link of the calendar file of an interview (no login needed, can not be guessed).</summary>
    public string IcsPath(InterviewModel i) => $"Careers/interviews/{i.Id}/calendar.ics?s={_tokens.SignLink(IcsKey(i))}";

    public string? IcsUrl(InterviewModel i)
    {
        var api = SettingsOf(i.TenantId).ApiBaseUrl;
        return string.IsNullOrWhiteSpace(api) ? null : $"{api.TrimEnd('/')}/{IcsPath(i)}";
    }

    public bool VerifyIcs(InterviewModel i, string? signature) => _tokens.VerifyLink(IcsKey(i), signature);

    private static string IcsKey(InterviewModel i) => $"{i.TenantId}:{i.Id}:{i.CalendarUid}";

    public static string GoogleCalendarUrl(string title, DateTime startUtc, int minutes, string? location, string? details)
    {
        string f(DateTime d) => d.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        return "https://calendar.google.com/calendar/render?action=TEMPLATE"
               + "&text=" + Uri.EscapeDataString(title)
               + "&dates=" + f(startUtc) + "/" + f(startUtc.AddMinutes(minutes))
               + (string.IsNullOrWhiteSpace(location) ? "" : "&location=" + Uri.EscapeDataString(location))
               + (string.IsNullOrWhiteSpace(details) ? "" : "&details=" + Uri.EscapeDataString(details));
    }

    /// <summary>iCalendar file (RFC 5545). A cancelled interview sends METHOD:CANCEL with the same UID.</summary>
    public static string BuildIcs(InterviewModel i, string title, string? description, string organizerName)
    {
        string esc(string? v) => (v ?? "").Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r", "").Replace("\n", "\\n");
        string f(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc).ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);
        bool cancelled = i.Status == InterviewStatus.Cancelled;
        var sb = new StringBuilder();
        void L(string line) => sb.Append(line).Append("\r\n");
        L("BEGIN:VCALENDAR");
        L("VERSION:2.0");
        L("PRODID:-//ESS//Recruitment//EN");
        L("CALSCALE:GREGORIAN");
        L("METHOD:" + (cancelled ? "CANCEL" : "PUBLISH"));
        L("BEGIN:VEVENT");
        L("UID:" + i.CalendarUid);
        L("SEQUENCE:" + i.CalendarSequence);
        L("DTSTAMP:" + f(DateTime.UtcNow));
        L("DTSTART:" + f(i.ScheduledAt));
        L("DTEND:" + f(i.ScheduledAt.AddMinutes(i.DurationMinutes)));
        L("SUMMARY:" + esc(title));
        var loc = i.Mode == InterviewMode.Online ? i.MeetingUrl : i.Location;
        if (!string.IsNullOrWhiteSpace(loc)) L("LOCATION:" + esc(loc));
        if (!string.IsNullOrWhiteSpace(i.MeetingUrl)) L("URL:" + esc(i.MeetingUrl));
        L("DESCRIPTION:" + esc(description));
        L("ORGANIZER;CN=" + esc(organizerName) + ":mailto:noreply@ess.local");
        L("STATUS:" + (cancelled ? "CANCELLED" : "CONFIRMED"));
        L("BEGIN:VALARM");
        L("TRIGGER:-PT30M");
        L("ACTION:DISPLAY");
        L("DESCRIPTION:" + esc(title));
        L("END:VALARM");
        L("END:VEVENT");
        L("END:VCALENDAR");
        return sb.ToString();
    }

    // ------------------------------------------------------------------ e-mails

    /// <summary>Bilingual e-mail: Arabic block (RTL) then English block.</summary>
    public async Task<bool> SendAsync(string? to, string subjectEn, string subjectAr, string bodyEn, string bodyAr)
    {
        if (string.IsNullOrWhiteSpace(to)) return false;
        var html = $@"<div style=""font-family:Tahoma,Arial,sans-serif;font-size:14px;color:#29343d"">
<div dir=""rtl"" style=""text-align:right"">{bodyAr}</div>
<hr style=""border:0;border-top:1px solid #e0e6eb;margin:20px 0"">
<div dir=""ltr"">{bodyEn}</div></div>";
        try
        {
            await _email.SendEmailAsync(to, $"{subjectAr} | {subjectEn}", html);
            return true;
        }
        catch (Exception ex)
        {
            _logger?.LogWarning(ex, "Recruitment e-mail to {To} failed", to);
            return false;
        }
    }

    public static string H(string? s) => WebUtility.HtmlEncode(s ?? "");

    public static string Button(string? url, string text) =>
        string.IsNullOrWhiteSpace(url) ? "" : $@"<p><a href=""{H(url)}"" style=""display:inline-block;background:#635bff;color:#fff;padding:10px 18px;border-radius:8px;text-decoration:none"">{H(text)}</a></p>";

    public static string Link(string? url, string text) => string.IsNullOrWhiteSpace(url) ? "" : $@"<a href=""{H(url)}"">{H(text)}</a>";

    public static string Rows(params (string label, string? value)[] rows) =>
        "<table style=\"border-collapse:collapse\">" + string.Concat(rows.Where(r => !string.IsNullOrWhiteSpace(r.value))
            .Select(r => $"<tr><td style=\"padding:3px 12px 3px 0;color:#526b7a\">{H(r.label)}</td><td style=\"padding:3px 0\"><b>{H(r.value)}</b></td></tr>")) + "</table>";

    public static (string en, string ar) TypeName(InterviewType t) => t switch
    {
        InterviewType.Phone => ("Phone interview", "مقابلة هاتفية"),
        InterviewType.Hr => ("HR interview", "مقابلة الموارد البشرية"),
        InterviewType.Technical => ("Technical interview", "مقابلة فنية"),
        InterviewType.Panel => ("Panel interview", "مقابلة لجنة"),
        _ => ("Final interview", "مقابلة نهائية")
    };

    public static (string en, string ar) ModeName(InterviewMode m) => m switch
    {
        InterviewMode.Online => ("Online", "عن بُعد (أونلاين)"),
        InterviewMode.Phone => ("By phone", "بالهاتف"),
        _ => ("In person", "حضوري")
    };
}
