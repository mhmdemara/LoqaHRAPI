using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Dtos.Tenant
{
    public class TenantDto
    {
        

        [MaxLength(20)]
        public string Name { get; set; }

        [MaxLength(20)]
        public string NormalizedName { get; set; }

        [MaxLength(100)]
        public string? Description { get; set; }


        [MaxLength(100)]
        public string? LogURL { get; set; }


        [MaxLength(300)]
        public string SupportEmail { get; set; }

        [MaxLength(20)]
        public string SupportPhone { get; set; }
    }
}
