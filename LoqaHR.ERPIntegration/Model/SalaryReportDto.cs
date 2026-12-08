using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.ERPIntegration.Model
{
    public class SalaryReportDto
    {
        [StringLength(20)]
        public string SalaryCodeID { get; set; }

        [StringLength(25)]
        public string WorkerCodeID { get; set; }

        public int? RequestID { get; set; } = 0;
    }

    public class SalaryReportERPDto : SalaryReportDto
    {
        public string CompanyCodeID { get; set; }
    }
}
