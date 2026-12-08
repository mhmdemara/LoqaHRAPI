using LoqaHR.Access.Enum;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.Salaries
{
    public class SalaryDetailsDto : CreateSalaryDetailsDto
    {

    }
    public class CreateSalaryDetailsDto
    {
        public long RecID { get; set; }

        [StringLength(20)]
        public string SalaryCodeID { get; set; }

        [StringLength(20)]
        public string PayRollCodes { get; set; }

        [StringLength(20)]
        public string PayRollCodeID { get; set; }

        [StringLength(25)]
        public string WorkerCodeID { get; set; }

        public float Credit { get; set; }

        public float Debit { get; set; }
        [StringLength(4)]
        public string DataAreaId { get; set; }
    }
    public class UpdateSalaryDetailsDto : CreateSalaryDetailsDto
    {
        public int ID { get; set; }
    }
}
