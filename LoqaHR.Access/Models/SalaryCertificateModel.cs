using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models
{

    public class SalaryCertificateModel : BaseModel
    {
        public DateTime TransDate { get; set; }
        public int UserId { get; set; }

        public int LetterTypeId { get; set; }

        public bool WithSalary { get; set; }

        [StringLength(120)]
        public string ToWhom { get; set; }


        public bool? Integrated { get; set; } = false;

        [ForeignKey("UserId")]
        public virtual AppUser AppUser { get; set; }

        [ForeignKey("LetterTypeId")]
        public virtual LetterTypeModel CertificateType { get; set;}

    }

}
