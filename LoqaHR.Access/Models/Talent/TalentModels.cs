using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.Organization;

namespace LoqaHR.Access.Models.Talent
{
    // =====================================================================================
    //  Phase 2 / module 3: talent management — talent reviews (9-box: performance × potential,
    //  manager input then HR calibration), key talent, succession for critical positions and
    //  career paths between job positions. Internal opportunities are recruitment openings
    //  posted on the "Internal" channel (no table here).
    // =====================================================================================

    public enum TalentReviewStatus
    {
        Draft = 0,
        /// <summary>Managers propose performance and potential for their team.</summary>
        ManagerInput = 1,
        /// <summary>HR calibrates the ratings.</summary>
        Calibration = 2,
        Closed = 3,
    }

    public enum TalentLevel
    {
        Low = 1,
        Medium = 2,
        High = 3,
    }

    public enum SuccessorReadiness
    {
        ReadyNow = 0,
        OneYear = 1,
        TwoPlusYears = 2,
    }

    public enum SuccessorStatus
    {
        /// <summary>Nominated by a manager, waiting for HR.</summary>
        Proposed = 0,
        Approved = 1,
    }

    public enum PositionCriticality
    {
        Important = 1,
        High = 2,
        Critical = 3,
    }

    public enum CareerMoveType
    {
        Promotion = 0,
        Lateral = 1,
    }

    /// <summary>A talent review session (calibration) for a department or the whole company.</summary>
    public class TalentReviewModel : BaseModel
    {
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        /// <summary>null = every department.</summary>
        [MaxLength(50)]
        public string? DepartmentCode { get; set; }

        /// <summary>Performance sources: the goal plans of this cycle and / or the 360 results of this cycle.</summary>
        public int? GoalCycleId { get; set; }
        public int? EvalCycleId { get; set; }

        /// <summary>Scores under this are low performance (1), from it up to High are medium (2).</summary>
        [Column(TypeName = "decimal(5,2)")]
        public decimal LowThreshold { get; set; } = 60;

        /// <summary>Scores from this are high performance (3).</summary>
        [Column(TypeName = "decimal(5,2)")]
        public decimal HighThreshold { get; set; } = 85;

        public TalentReviewStatus Status { get; set; } = TalentReviewStatus.Draft;

        public DateTime? ClosedAt { get; set; }

        public List<TalentReviewEntryModel> Entries { get; set; } = new();
    }

    /// <summary>One employee in a talent review: proposed then calibrated performance and potential.</summary>
    public class TalentReviewEntryModel : BaseModel
    {
        public int ReviewId { get; set; }
        public TalentReviewModel? Review { get; set; }

        public int UserId { get; set; }
        public AppUser? User { get; set; }

        /// <summary>Direct manager when the review opened.</summary>
        public int? ManagerId { get; set; }

        /// <summary>0..100 from goals / 360 (null = no result).</summary>
        [Column(TypeName = "decimal(5,2)")]
        public decimal? PerformanceScore { get; set; }

        public TalentLevel? ManagerPerformance { get; set; }
        public TalentLevel? ManagerPotential { get; set; }

        [MaxLength(1000)]
        public string? ManagerNote { get; set; }

        public DateTime? ManagerSubmittedAt { get; set; }

        public TalentLevel? FinalPerformance { get; set; }
        public TalentLevel? FinalPotential { get; set; }

        [MaxLength(1000)]
        public string? CalibrationNote { get; set; }

        /// <summary>Risk the employee leaves.</summary>
        public TalentLevel? RiskOfLoss { get; set; }

        /// <summary>Impact on the business if he leaves.</summary>
        public TalentLevel? ImpactOfLoss { get; set; }

        /// <summary>Flagged by HR as a key talent whatever the box.</summary>
        public bool IsKeyTalent { get; set; }
    }

    /// <summary>A position whose vacancy would hurt the business, with its successors.</summary>
    public class CriticalPositionModel : BaseModel
    {
        public int JobPositionId { get; set; }
        public JobPositionModel? JobPosition { get; set; }

        /// <summary>Who holds it now (optional).</summary>
        public int? IncumbentUserId { get; set; }

        public PositionCriticality Criticality { get; set; } = PositionCriticality.High;

        /// <summary>Risk the position becomes vacant (retirement, resignation…).</summary>
        public TalentLevel VacancyRisk { get; set; } = TalentLevel.Medium;

        [MaxLength(1000)]
        public string? Notes { get; set; }

        public bool IsActive { get; set; } = true;

        public List<SuccessorModel> Successors { get; set; } = new();
    }

    public class SuccessorModel : BaseModel
    {
        public int PositionId { get; set; }
        public CriticalPositionModel? Position { get; set; }

        public int UserId { get; set; }
        public AppUser? User { get; set; }

        public SuccessorReadiness Readiness { get; set; }

        public SuccessorStatus Status { get; set; } = SuccessorStatus.Proposed;

        [MaxLength(1000)]
        public string? Notes { get; set; }

        public int NominatedBy { get; set; }
        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedAt { get; set; }
    }

    /// <summary>A possible move from one job position to another.</summary>
    public class CareerPathModel : BaseModel
    {
        public int FromJobPositionId { get; set; }
        public JobPositionModel? FromJobPosition { get; set; }

        public int ToJobPositionId { get; set; }
        public JobPositionModel? ToJobPosition { get; set; }

        public CareerMoveType MoveType { get; set; }

        /// <summary>Usual years in the first job before the move.</summary>
        [Column(TypeName = "decimal(4,1)")]
        public decimal? TypicalYears { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }
    }
}
