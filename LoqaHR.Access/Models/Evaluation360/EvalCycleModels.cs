using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.Evaluation360;

/// <summary>An evaluation period (e.g. "Annual 360 - 2026").</summary>
public class EvalCycleModel : BaseModel
{
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public EvalCycleStatus Status { get; set; } = EvalCycleStatus.Draft;

    /// <summary>Max value of the rating scale (5 = 1..5).</summary>
    public int RatingScale { get; set; } = 5;

    /// <summary>
    /// Anonymity threshold: Peer / Subordinate groups with fewer responses than this
    /// are not shown separately to the evaluated employee.
    /// </summary>
    public int MinRatersToShow { get; set; } = 3;

    /// <summary>When published, the evaluated employee can see his own summary.</summary>
    public bool ShowResultsToEmployee { get; set; } = true;

    /// <summary>Goal cycle whose plan scores are part of the final score (null = 360 only).</summary>
    public int? GoalCycleId { get; set; }

    /// <summary>0..100: share of the goals score in the final score.</summary>
    [System.ComponentModel.DataAnnotations.Schema.Column(TypeName = "decimal(5,2)")]
    public decimal GoalsWeight { get; set; }

    public DateTime? LaunchedAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public DateTime? PublishedAt { get; set; }

    public virtual ICollection<EvalParticipantModel> Participants { get; set; } = new List<EvalParticipantModel>();
}

/// <summary>An employee being evaluated inside a cycle.</summary>
public class EvalParticipantModel : BaseModel
{
    public int CycleId { get; set; }

    [ForeignKey("CycleId")]
    public virtual EvalCycleModel? Cycle { get; set; }

    public int EmployeeId { get; set; }

    [ForeignKey("EmployeeId")]
    public virtual AppUser? Employee { get; set; }

    public int TemplateId { get; set; }

    [ForeignKey("TemplateId")]
    public virtual EvalTemplateModel? Template { get; set; }

    /// <summary>Snapshot of the direct manager at generation time.</summary>
    public int? ManagerId { get; set; }

    public EvalParticipantStatus Status { get; set; } = EvalParticipantStatus.Pending;

    /// <summary>Final weighted score as a percentage (0-100). Calculated when the cycle is closed.</summary>
    [Column(TypeName = "decimal(6,2)")]
    public decimal? FinalScore { get; set; }

    public DateTime? CalculatedAt { get; set; }

    public virtual ICollection<EvalAssignmentModel> Assignments { get; set; } = new List<EvalAssignmentModel>();
}

/// <summary>A rater who must evaluate a participant.</summary>
public class EvalAssignmentModel : BaseModel
{
    public int ParticipantId { get; set; }

    [ForeignKey("ParticipantId")]
    public virtual EvalParticipantModel? Participant { get; set; }

    public int RaterId { get; set; }

    [ForeignKey("RaterId")]
    public virtual AppUser? Rater { get; set; }

    public EvalRaterType RaterType { get; set; }

    public EvalAssignmentStatus Status { get; set; } = EvalAssignmentStatus.Pending;

    [StringLength(2000)]
    public string? OverallComment { get; set; }

    public DateTime? SubmittedAt { get; set; }

    /// <summary>True when HR added the rater manually instead of the template rules.</summary>
    public bool IsManual { get; set; }

    public virtual ICollection<EvalAnswerModel> Answers { get; set; } = new List<EvalAnswerModel>();
}

public class EvalAnswerModel : BaseModel
{
    public int AssignmentId { get; set; }

    [ForeignKey("AssignmentId")]
    public virtual EvalAssignmentModel? Assignment { get; set; }

    public int QuestionId { get; set; }

    [ForeignKey("QuestionId")]
    public virtual EvalQuestionModel? Question { get; set; }

    public int? Score { get; set; }

    [StringLength(2000)]
    public string? Comment { get; set; }
}
