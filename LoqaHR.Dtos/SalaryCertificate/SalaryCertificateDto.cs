using LoqaHR.Access.Enum;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Dtos.SalaryCertificate
{
    public class SalaryCertificateDto
    {
        public int Id { get; set; }
        public string? WorkerName { get; set; }

        public string? WorkerCodeID { get; set; }
        public DateTime TransDate { get; set; }
        //public int UserId { get; set; }

        [StringLength(120)]
        public string ToWhom { get; set; }
        public string LetterTypeName { get; set; }

        public bool WithSalary { get; set; }
        public string UserName { get; set; }

    }
    public class CreateSalaryCertificate
    {
        public int Id { get; set; }
        public DateTime TransDate { get; set; }
       // public int UserId { get; set; }

        [StringLength(120)]
        public string ToWhom { get; set; }
        public int LetterTypeId { get; set; }

        public bool WithSalary { get; set; }
    }
    public class UpdateSalaryCertificate : CreateSalaryCertificate
    {
        public int Id { get; set; }
    }
}
