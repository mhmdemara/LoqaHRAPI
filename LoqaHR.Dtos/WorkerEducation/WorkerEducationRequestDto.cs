using LoqaHR.Access.Models.HRModels;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Dtos.WorkerEducation
{
    public class WorkerEducationRequestDto
    {
        public int Id { get; set; }

        public string? CreditBasis { get; set; }
        public string? StartDate { get; set; }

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

        public string? DurationUnit { get; set; }

        [StringLength(60)]
        public string? EducationDiscipline { get; set; }

        public string? EducationLevel { get; set; }

        public string? EndDate { get; set; }

        public string? Notes { get; set; }
        [Column(TypeName = "decimal(10, 2)")]
        public decimal GradePointAverage { get; set; }
        [Column(TypeName = "decimal(10, 2)")]
        public decimal GradeScale { get; set; }

        public string? SecondaryEmphasis { get; set; }
        public string? WorkerName { get; set; }

        public string? CreatedOn { get; set; }
    }

    public class CreateWorkerEducationRequest
    {
        public HRCreditBasis CreditBasis { get; set; }
        public string? StartDate { get; set; }

        public decimal CreditsCompleted { get; set; }
        public decimal CreditsEarned { get; set; }

        public decimal CreditsNeeded { get; set; }
        [StringLength(60)]
        public string? Description { get; set; }

        public decimal Duration { get; set; }

        public HRDurationUnit DurationUnit { get; set; }

        [StringLength(60)]
        public string? EducationDiscipline { get; set; }

        public int EducationLevelId { get; set; }

        public string EndDate { get; set; }

        [StringLength(60)]
        public string? Notes { get; set; }

        public decimal GradePointAverage { get; set; }

        public decimal GradeScale { get; set; }

        [StringLength(60)]
        public string? SecondaryEmphasis { get; set; }
    }

    public class UpdateWorkerEducationRequest : CreateWorkerEducationRequest
    {
        public int Id { get; set; }
    }
}
