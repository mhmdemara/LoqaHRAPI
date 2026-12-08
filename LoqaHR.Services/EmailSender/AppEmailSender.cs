using LoqaHR.Access.DbContext;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Mail;

namespace LoqaHR.Services.EmailSender
{
    public class AppEmailSender : IAppEmailSender
    {
        private readonly AppDbContext _context;
        private readonly ILogger _logger;
        public AppEmailSender(AppDbContext context,ILogger logger)
        {
            _context = context;
            _logger = logger;
        }
        public async Task SendEmailAsync(string Toemail, string subject, string htmlMessage, string Mailcc = "", bool AttachUserManual = false, MemoryStream? _attachment = null, bool IsBccEmail = false)
        {
            try
            {
                var _emailConfig = _context.EmailConfig.FirstOrDefault();
                using (var client = new SmtpClient(_emailConfig.SmtpServer, _emailConfig.Port))
                {
                    client.Credentials = new NetworkCredential(_emailConfig.UserName, _emailConfig.Password);
                    client.EnableSsl = _emailConfig.EnableSsl;

                    var mailMessage = new MailMessage
                    {
                        From = new MailAddress(_emailConfig.From),
                        Subject = subject,
                        Body = htmlMessage ?? "-",
                        IsBodyHtml = htmlMessage != null
                    };

                    if (AttachUserManual)
                    {
                        try
                        {
                            string folderName = "Upload/HR/HalaMeenaUserManual.pdf";
                            var newPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", folderName);
                            if (!string.IsNullOrEmpty(newPath))
                            {
                                Attachment attachment = new Attachment(newPath);
                                mailMessage.Attachments.Add(attachment);
                            }
                        }
                        catch
                        {
                        }
                    }

                    if (_attachment != null)
                    {
                        try
                        {
                            var attachment = new Attachment(
                                _attachment,
                                "DailyReport.xlsx",
                                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
                            );
                            mailMessage.Attachments.Add(attachment);
                        }
                        catch
                        {
                        }
                    }

                    if (!string.IsNullOrEmpty(Toemail))
                    {
                        string[] ToemailList = Toemail.Split(",");
                        foreach (var item in ToemailList)
                        {
                            if (!string.IsNullOrEmpty(item))
                                mailMessage.To.Add(item);
                        }
                    }

                    if (!string.IsNullOrEmpty(Mailcc))
                    {
                        string[] MailccList = Mailcc.Split(",");
                        foreach (var item in MailccList)
                        {
                            if (!string.IsNullOrEmpty(item))
                            {
                                if (IsBccEmail)
                                    mailMessage.Bcc.Add(item);
                                else
                                    mailMessage.CC.Add(item);
                            }
                        }
                    }

                    if (!string.IsNullOrEmpty(_emailConfig.EmailCC))
                    {
                        if (IsBccEmail)
                            mailMessage.Bcc.Add(_emailConfig.EmailCC);
                        else
                            mailMessage.CC.Add(_emailConfig.EmailCC);
                    }

                    await client.SendMailAsync(mailMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.Log(LogLevel.Error , ex.ToString());
            }
        }
    }
}
