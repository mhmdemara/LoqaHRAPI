using LoqaHR.Access.Enum;
using LoqaHR.Access.Models;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.Salaries
{
    public class SalaryDto : CreateSalaryDto
    {

       // public virtual List<SalaryDetailsDto> SalaryDetails { get; set; }

    }
    public class CreateSalaryDto
    {
        //public int MonthID { get; set; }
        //public int YearID { get; set; }
        public long RecID { get; set; }

        [StringLength(20)]
        public string SalaryCodeID { get; set; }

        [StringLength(25)]
        public string WorkerCodeID { get; set; }

        public float NetSalary { get; set; }

        public float DeservesSalary { get; set; }

        public int ActualDays { get; set; }

        public int SalaryMonth { get; set; }

        public int SalaryYear { get; set; }

        public bool Posted { get; set; }
        [StringLength(4)]
        public string DataAreaId { get; set; }

        public List<SalaryDetailsDto> SalaryDetails { get; set; }

    }
    public class UpdateSalaryDto : CreateSalaryDto
    {
        public int Id { get; set; }
    }

    public class SalaryReportDto
    {
        [StringLength(20)]
        public string SalaryCodeID { get; set; }

        [StringLength(25)]
        public string WorkerCodeID { get; set; }

        public int? RequestID { get; set; } = 0;
        
    }

}
