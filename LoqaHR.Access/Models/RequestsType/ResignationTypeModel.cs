using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.RequestsType
{
    public class ResignationTypeModel : BaseModel
    {
        [StringLength(100)]
        public string Name { get; set; }

        /// <summary>D365 end-of-service type (payroll code) used when the approved resignation is sent as an EOS request.</summary>
        [MaxLength(20)]
        public string? ERPCode { get; set; }
    }
}
