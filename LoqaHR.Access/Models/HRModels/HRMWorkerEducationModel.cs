using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LoqaHR.Access.Models.HRModels
{
    public class HRMWorkerEducationModel : BaseModel
    {
        public HRCreditBasis CreditBasis { get; set; }
        public DateTime StartDate { get; set; }
        [Column(TypeName = "decimal(10, 2)")]
        public decimal CreditsCompleted { get; set; }
        [Column(TypeName = "decimal(10, 2)")]
        public decimal CreditsEarned { get; set; }
        [Column(TypeName = "decimal(10, 2)")]
        public decimal CreditsNeeded { get; set; }
        [StringLength(60)]
        public string? Description { get; set; }
        [Column(TypeName = "decimal(10, 2)")]
        public decimal Duration { get; set; }

        public HRDurationUnit DurationUnit { get; set; }

        [StringLength(60)]
        public string? EducationDiscipline { get; set; }

        public int EducationLevelId { get; set; }

        public DateTime EndDate { get; set; }

        [StringLength(60)]
        public string? Notes { get; set; }
        [Column(TypeName = "decimal(10, 2)")]
        public decimal GradePointAverage { get; set; }
        [Column(TypeName = "decimal(10, 2)")]
        public decimal GradeScale { get; set; }

        [StringLength(60)]
        public string? SecondaryEmphasis { get; set; }


        [Display(Name = "Requested By")]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public AppUser User { get; set; }

        [ForeignKey("EducationLevelId")]
        public HRMEducationLevelModel EducationLevel { get; set; }
    }

    public enum HRCreditBasis
    {
        Semester, Quarter, Trimester, Term, Other
    }
    public enum HRDurationUnit
    {
        Days, Months, Years, All
    }

    public class HRMEducationLevelModel : BaseModel
    {
        [StringLength(60)]
        public string? EducationLevelId { get; set; }

        [StringLength(60)]
        public string? Description { get; set; }
    }


}
