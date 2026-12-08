using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models
{
    public class HR_SalaryModel : BaseModel
    {
        public int MonthID { get; set; }
        public int YearID { get; set; }
        public long RecID { get; set; }

        [StringLength(20)]
        public string SalaryCodeID { get; set; }

        [StringLength(25)]
        public string WorkerCodeID { get; set; }

        //public float NetSalary { get; set; }

        public float DeservesSalary { get; set; }

        public int ActualDays { get; set; }

        public int SalaryMonth { get; set; }

        public int SalaryYear { get; set; }

        public bool Posted { get; set; }
        [StringLength(4)]
        public string DataAreaId { get; set; }

        public virtual List<HR_SalaryDetailsModel> SalaryDetails { get; set; }

        public float NetSalary
        {
            get
            {
                float totalNet = 0;
                if (SalaryDetails != null)
                {
                    totalNet = SalaryDetails.Sum(c => c.Credit - c.Debit);
                }
                return totalNet;
            }
        }
    }

    public class HR_SalaryDetailsModel
    {
        [DatabaseGeneratedAttribute(DatabaseGeneratedOption.Identity)]
        public int ID { get; set; }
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


        public virtual HR_SalaryModel slry { get; set; }
    }
}
