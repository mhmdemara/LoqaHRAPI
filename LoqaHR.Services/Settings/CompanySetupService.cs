using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using LoqaHR.Services.EmailSender;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Settings
{
    /// <summary>
    /// Company setup: a checklist of what a new company has to configure before the system behaves (time zone,
    /// e-mail server, branches, leave types, holidays, approvals, work schedules, managers), and the company's
    /// e-mail server (SMTP) with a write-only, encrypted password.
    /// </summary>
    public class CompanySetupService
    {
        private readonly AppDbContext _db;
        private readonly ITenantSettings _settings;
        private readonly ISecretProtector _protector;
        private readonly IAppEmailSender _email;

        public CompanySetupService(AppDbContext db, ITenantSettings settings, ISecretProtector protector, IAppEmailSender email)
        {
            _db = db;
            _settings = settings;
            _protector = protector;
            _email = email;
        }

        // ------------------------------------------------------------------ checklist

        public async Task<ResponseDTO> ChecklistAsync()
        {
            var s = await _settings.CurrentAsync();
            var year = DateTime.UtcNow.Year;
            var active = _db.Users.AsNoTracking().Where(u => u.Status == UserStatus.Active);

            var email = await _db.EmailConfig.AsNoTracking().FirstOrDefaultAsync();
            var branches = await _db.Branches.AsNoTracking().CountAsync();
            var branchesWithoutErp = await _db.Branches.AsNoTracking().CountAsync(b => b.ERPCode == null || b.ERPCode == "");
            var leaveTypes = await _db.LeaveTypes!.AsNoTracking().CountAsync();
            var holidays = await _db.Holidays.AsNoTracking().CountAsync(h => h.Date.Year == year);
            var workflows = await _db.WorkflowTypes.AsNoTracking().Where(w => w.IsActive && w.Steps.Any()).Select(w => w.TargetEntity).ToListAsync();
            var withoutSchedule = await active.CountAsync(u => !u.Schedules.Any());
            var withoutManager = await active.CountAsync(u => u.ParentId == null);

            var items = new List<SetupItemDto>
            {
                new("timeZone", s.String(TenantSettingsCatalog.Keys.TimeZone) is string tz && tz != "UTC", null, "/settings/company"),
                new("email", email != null && !string.IsNullOrWhiteSpace(email.SmtpServer) && !string.IsNullOrWhiteSpace(email.From), null, "/settings/email"),
                new("branches", branches > 0 && branchesWithoutErp == 0, branches == 0 ? 0 : branchesWithoutErp, "/branches/branches-list"),
                new("leaveTypes", leaveTypes > 0, leaveTypes, "/organization/leave"),
                new("holidays", holidays > 0, holidays, "/organization/holiday"),
                new("workflows", workflows.Contains("LeaveRequests"), workflows.Count, "/workflow-management/list"),
                new("schedules", withoutSchedule == 0, withoutSchedule, "/work-shifts/work-shifts-list"),
                // the head of the company has no manager: one is expected
                new("managers", withoutManager <= 1, withoutManager, "/users/list"),
                new("hrReport", !string.IsNullOrWhiteSpace(s.String(TenantSettingsCatalog.Keys.HrDailyEmailRecipients)), null, "/settings/company") { Optional = true },
            };
            return ResponseDTO.Succeeded(_data: new
            {
                items,
                done = items.Count(i => i.Ok && !i.Optional),
                total = items.Count(i => !i.Optional),
            });
        }

        // ------------------------------------------------------------------ e-mail server

        public async Task<ResponseDTO> GetEmailAsync()
        {
            var c = await _db.EmailConfig.AsNoTracking().FirstOrDefaultAsync();
            return ResponseDTO.Succeeded(_data: new EmailServerDto
            {
                CompanyName = c?.CompanyName,
                From = c?.From,
                SmtpServer = c?.SmtpServer,
                Port = c?.Port ?? 587,
                UserName = c?.UserName,
                HasPassword = !string.IsNullOrEmpty(c?.Password),
                EmailCC = c?.EmailCC,
                EnableSsl = c?.EnableSsl ?? true,
            });
        }

        /// <summary>Saves the server. A blank password keeps the stored one; a new one is stored encrypted.</summary>
        public async Task<ResponseDTO> SaveEmailAsync(EmailServerDto dto)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(dto.SmtpServer)) errors.Add("The SMTP server is required");
            if (dto.Port is < 1 or > 65535) errors.Add("The port must be between 1 and 65535");
            if (string.IsNullOrWhiteSpace(dto.From) || !System.Net.Mail.MailAddress.TryCreate(dto.From.Trim(), out _))
                errors.Add("The sender (From) must be an e-mail address");
            if (errors.Count > 0) return ResponseDTO.ErrorData(string.Join(Environment.NewLine, errors), errors);

            var c = await _db.EmailConfig.FirstOrDefaultAsync();
            if (c == null)
            {
                c = new EmailConfigModel();
                _db.EmailConfig.Add(c);
            }
            c.CompanyName = (dto.CompanyName ?? "").Trim();
            c.From = dto.From!.Trim();
            c.SmtpServer = dto.SmtpServer!.Trim();
            c.Port = dto.Port;
            c.UserName = (dto.UserName ?? "").Trim();
            c.EmailCC = (dto.EmailCC ?? "").Trim();
            c.EnableSsl = dto.EnableSsl;
            if (!string.IsNullOrEmpty(dto.Password)) c.Password = _protector.Protect(dto.Password);
            else c.Password ??= "";
            await _db.SaveChangesAsync();
            return ResponseDTO.Succeeded("Saved");
        }

        /// <summary>Sends a test e-mail to the user with the saved server.</summary>
        public async Task<ResponseDTO> TestEmailAsync(int userId)
        {
            var to = await _db.Users.AsNoTracking().Where(u => u.Id == userId).Select(u => u.Email).FirstOrDefaultAsync();
            if (string.IsNullOrWhiteSpace(to)) return ResponseDTO.Error("Your account has no e-mail address");
            try
            {
                await _email.SendEmailOrThrowAsync(to, "LoqaHR test e-mail", "<p>The e-mail server of your company works.</p>");
                return ResponseDTO.Succeeded($"Sent to {to}");
            }
            catch (Exception ex)
            {
                return ResponseDTO.Error($"Not sent: {ex.GetBaseException().Message}");
            }
        }
    }

    public record SetupItemDto(string Key, bool Ok, int? Count, string Route)
    {
        /// <summary>Recommended, not required: not counted in done / total.</summary>
        public bool Optional { get; init; }
    }

    public class EmailServerDto
    {
        public string? CompanyName { get; set; }
        public string? From { get; set; }
        public string? SmtpServer { get; set; }
        public int Port { get; set; } = 587;
        public string? UserName { get; set; }
        /// <summary>Write only: blank keeps the stored password.</summary>
        public string? Password { get; set; }
        /// <summary>Read only: a password is stored.</summary>
        public bool HasPassword { get; set; }
        public string? EmailCC { get; set; }
        public bool EnableSsl { get; set; } = true;
    }
}
