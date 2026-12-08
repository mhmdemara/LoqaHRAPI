using LoqaHR.Services.BackgroundJobs.Abstractions;
using LoqaHR.Services.EmailSender;

namespace LoqaHR.Services.BackgroundJobs.Handlers
{
    /// <summary>Sends an e-mail through the app's SMTP sender, so no request waits for the mail server.</summary>
    [JobName("notifications.email")]
    public class EmailPayload
    {
        public List<string> To { get; set; } = new();
        public string Subject { get; set; } = string.Empty;

        /// <summary>HTML</summary>
        public string Content { get; set; } = string.Empty;
    }

    public class EmailJob : IJobHandler<EmailPayload>
    {
        private readonly IAppEmailSender _email;

        public EmailJob(IAppEmailSender email)
        {
            _email = email;
        }

        public async Task HandleAsync(EmailPayload payload, JobContext context, CancellationToken cancellationToken)
        {
            var to = payload.To.Where(e => !string.IsNullOrWhiteSpace(e)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (to.Count == 0) throw new PermanentJobException("Email has no recipients.");

            foreach (var address in to)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await _email.SendEmailAsync(address, payload.Subject, payload.Content);
            }
            context.Result = new { sent = to.Count };
        }
    }
}
