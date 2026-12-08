using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models
{
    public class AzureConfigurationModel : NoTenantBaseModel
    {
        [StringLength(150)]
        public string AzureInstance { get; set; }
        [StringLength(150)]
        public string AzureDomain { get; set; }

        [StringLength(150)]
        public string TenantDomain { get; set; }

        [StringLength(150)]
        public string AzureTenantId { get; set; }
        [StringLength(150)]
        public string ClientId { get; set; }

        [StringLength(150)]
        public string ClientSecret { get; set; }

        [StringLength(150)]
        public string CallbackPath { get; set; }

        [StringLength(150)]
        public string MobileCallbackPath { get; set; }

        
    }
}