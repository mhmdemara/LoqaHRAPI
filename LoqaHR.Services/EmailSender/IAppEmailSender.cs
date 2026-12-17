using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Services.EmailSender
{
    public interface IAppEmailSender
    {
        Task SendEmailAsync(string email, string subject, string htmlMessage, string _cc = "", bool AttachUserManual = false , MemoryStream? _attachment = null ,bool IsBccEmail = false);

        /// <summary>Sends one message and throws when it fails (unlike SendEmailAsync, which only logs).</summary>
        Task SendEmailOrThrowAsync(string to, string subject, string htmlMessage);
    }
}
