using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.ERPBasicCofig.Model
{
    public class APIAuthenticateContract
    {
        public string ClientSecret { get; set; }
        public string ApplicationId { get; set; } = "";
        public string BaseURL { get; set; }

        public string? DataAreaId { get; set; } = "";

        public string SubURL { get; set; }

        public string Authority { get; set; }
    }
}
