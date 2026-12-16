using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.RequestsType
{
    public class LoanTypeModel : BaseModel
    {
        [Required(ErrorMessage = "Loan Type Name is required")]
        [MaxLength(60, ErrorMessage = "Name can't be longer than 60 characters")]
        public string Name { get; set; }

        /// <summary>D365 loan payroll code (MSTLoans.LoanType); needed to send approved loans to D365.</summary>
        [MaxLength(20)]
        public string? ERPCode { get; set; }
    }
}
