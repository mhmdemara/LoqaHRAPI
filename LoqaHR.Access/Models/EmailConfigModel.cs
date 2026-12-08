
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models
{
   public class EmailConfigModel : BaseModel
    {
        public string CompanyName { get; set; }
        public string From { get; set; }
        public string SmtpServer { get; set; }
        public int Port { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }

        public string? EmailCC { get; set; } = "";
        public bool EnableSsl { get; set; } = true;
    }
}
