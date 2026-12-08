using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models
{
    public class SalaryReportModel : BaseModel
    {
        [StringLength(20)]
        public string SalaryCodeID { get; set; }

        [StringLength(25)]
        public string WorkerCodeID { get; set; }

        public bool? IsIntegrated { get; set; } = false;
    }
}
