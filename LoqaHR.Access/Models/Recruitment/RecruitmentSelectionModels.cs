using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.Recruitment;

// =====================================================================================
//  Batch 2: screening, interviews, assessments, final selection and job offers.
//  Users (panel members, approvers, reporting manager) = AspNetUsers.Id, as in batch 1.
// =====================================================================================

// ------------------------------------------------------------------ screening

/// <summary>Weighted screening template (e.g. Qualification 15%, Experience 25%...). Weights are configurable.</summary>
public class ScreeningTemplateModel : BaseModel
{
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(150)]
    public string? NameAr { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>Used for openings without a template.</summary>
    public bool IsDefault { get; set; }

    public bool IsActive { get; set; } = true;

    public virtual ICollection<ScreeningCriterionModel> Criteria { get; set; } = new List<ScreeningCriterionModel>();
}

public class ScreeningCriterionModel : BaseModel
{
    public int TemplateId { get; set; }

    public virtual ScreeningTemplateModel? Template { get; set; }

    [StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [StringLength(120)]
    public string? NameAr { get; set; }

    /// <summary>Drives the suggested score (experience years, languages...) shown to the recruiter.</summary>
    public ScreeningCriterionType Type { get; set; } = ScreeningCriterionType.Other;

    /// <summary>Weight in % (the total of a template is 100).</summary>
    [Column(TypeName = "decimal(5,2)")]
    public decimal Weight { get; set; }

    public int SortOrder { get; set; }

    [StringLength(300)]
    public string? Hint { get; set; }
}

/// <summary>Screening of one application (one per application, can be updated until the shortlist).</summary>
public class ApplicationScreeningModel : BaseModel
{
    public int ApplicationId { get; set; }

    public virtual JobApplicationModel? Application { get; set; }

    public int? TemplateId { get; set; }

    /// <summary>Weighted score 0 - 100.</summary>
    [Column(TypeName = "decimal(5,2)")]
    public decimal TotalScore { get; set; }

    public ScreeningRecommendation Recommendation { get; set; }

    [StringLength(2000)]
    public string? Notes { get; set; }

    public int? ScoredBy { get; set; }

    public DateTime ScoredAt { get; set; }

    public virtual ICollection<ApplicationScreeningScoreModel> Scores { get; set; } = new List<ApplicationScreeningScoreModel>();
}

public class ApplicationScreeningScoreModel : BaseModel
{
    public int ScreeningId { get; set; }

    public virtual ApplicationScreeningModel? Screening { get; set; }

    public int? CriterionId { get; set; }

    /// <summary>Copied: the template can change later, the result stays readable.</summary>
    [StringLength(120)]
    public string CriterionName { get; set; } = string.Empty;

    public ScreeningCriterionType Type { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal Weight { get; set; }

    /// <summary>1 - 5</summary>
    public int Score { get; set; }

    [StringLength(500)]
    public string? Comment { get; set; }
}

// ------------------------------------------------------------------ interviews

public class InterviewModel : BaseModel
{
    public int ApplicationId { get; set; }

    public virtual JobApplicationModel? Application { get; set; }

    public int JobOpeningId { get; set; }

    public int CandidateId { get; set; }

    public int Round { get; set; } = 1;

    public InterviewType Type { get; set; } = InterviewType.Hr;

    public InterviewMode Mode { get; set; } = InterviewMode.InPerson;

    public InterviewStatus Status { get; set; } = InterviewStatus.Scheduled;

    /// <summary>UTC.</summary>
    public DateTime ScheduledAt { get; set; }

    public int DurationMinutes { get; set; } = 60;

    [StringLength(300)]
    public string? Location { get; set; }

    [StringLength(500)]
    public string? MeetingUrl { get; set; }

    /// <summary>Instructions sent to the candidate.</summary>
    [StringLength(1000)]
    public string? CandidateNotes { get; set; }

    [StringLength(1000)]
    public string? StatusReason { get; set; }

    public int RescheduleCount { get; set; }

    /// <summary>Calendar (.ics) UID and sequence: a reschedule updates the same calendar event.</summary>
    [StringLength(80)]
    public string CalendarUid { get; set; } = string.Empty;

    public int CalendarSequence { get; set; }

    public DateTime? CompletedAt { get; set; }

    public virtual ICollection<InterviewPanelMemberModel> Panel { get; set; } = new List<InterviewPanelMemberModel>();

    public virtual ICollection<InterviewEvaluationModel> Evaluations { get; set; } = new List<InterviewEvaluationModel>();
}

public class InterviewPanelMemberModel : BaseModel
{
    public int InterviewId { get; set; }

    public virtual InterviewModel? Interview { get; set; }

    /// <summary>AspNetUsers.Id</summary>
    public int UserId { get; set; }

    public PanelRole Role { get; set; } = PanelRole.Member;

    /// <summary>Must submit an evaluation (observers do not).</summary>
    public bool EvaluationRequired { get; set; } = true;
}

/// <summary>Independent evaluation of one panel member (BR-08: all criteria before submit).</summary>
public class InterviewEvaluationModel : BaseModel
{
    public int InterviewId { get; set; }

    public virtual InterviewModel? Interview { get; set; }

    /// <summary>Evaluator (AspNetUsers.Id).</summary>
    public int EvaluatorId { get; set; }

    public EvaluationStatus Status { get; set; } = EvaluationStatus.Draft;

    public int? TechnicalKnowledge { get; set; }

    public int? Communication { get; set; }

    public int? ProblemSolving { get; set; }

    public int? RelevantExperience { get; set; }

    public int? JobFit { get; set; }

    [Column(TypeName = "decimal(4,2)")]
    public decimal? AverageScore { get; set; }

    public InterviewRecommendation? Recommendation { get; set; }

    [StringLength(2000)]
    public string? Strengths { get; set; }

    [StringLength(2000)]
    public string? Concerns { get; set; }

    [StringLength(2000)]
    public string? Comments { get; set; }

    public DateTime? SubmittedAt { get; set; }

    /// <summary>Changed by HR after submission (audited with the reason).</summary>
    public bool EditedByAdmin { get; set; }
}

// ------------------------------------------------------------------ assessments

/// <summary>Technical / language / personality / practical test linked to an application.</summary>
public class AssessmentModel : BaseModel
{
    public int ApplicationId { get; set; }

    public virtual JobApplicationModel? Application { get; set; }

    public AssessmentType Type { get; set; } = AssessmentType.Technical;

    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(150)]
    public string? Provider { get; set; }

    public DateTime? ScheduledAt { get; set; }

    public AssessmentStatus Status { get; set; } = AssessmentStatus.Pending;

    [Column(TypeName = "decimal(7,2)")]
    public decimal? Score { get; set; }

    [Column(TypeName = "decimal(7,2)")]
    public decimal? MaxScore { get; set; }

    public AssessmentResult Result { get; set; } = AssessmentResult.None;

    [StringLength(1000)]
    public string? Notes { get; set; }
}

// ------------------------------------------------------------------ final selection

/// <summary>Hiring recommendation: the selected candidate (+ backups) sent through the workflow ("HiringRecommendations").</summary>
public class HiringRecommendationModel : BaseModel
{
    [StringLength(30)]
    public string RecommendationNumber { get; set; } = string.Empty;

    public int JobOpeningId { get; set; }

    public int ApplicationId { get; set; }

    public virtual JobApplicationModel? Application { get; set; }

    public HiringRecommendationStatus Status { get; set; } = HiringRecommendationStatus.Draft;

    [StringLength(2000)]
    public string Justification { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? HrRecommendation { get; set; }

    [StringLength(1000)]
    public string? HiringManagerRecommendation { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? ProposedSalary { get; set; }

    public DateTime? ProposedJoiningDate { get; set; }

    /// <summary>Proposed salary over the requisition / opening range (usable in workflow conditions).</summary>
    public bool IsAboveRange { get; set; }

    public int? WorkflowInstanceId { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public int? ApprovedBy { get; set; }

    public virtual ICollection<HiringRecommendationBackupModel> Backups { get; set; } = new List<HiringRecommendationBackupModel>();
}

public class HiringRecommendationBackupModel : BaseModel
{
    public int RecommendationId { get; set; }

    public virtual HiringRecommendationModel? Recommendation { get; set; }

    public int ApplicationId { get; set; }

    public int Rank { get; set; }
}

// ------------------------------------------------------------------ offers

/// <summary>Offer letter template (HTML with {{Placeholders}}), one body per language.</summary>
public class OfferTemplateModel : BaseModel
{
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    public string BodyEn { get; set; } = string.Empty;

    public string BodyAr { get; set; } = string.Empty;

    public bool IsDefault { get; set; }

    public bool IsActive { get; set; } = true;
}

public class JobOfferModel : BaseModel
{
    [StringLength(30)]
    public string OfferNumber { get; set; } = string.Empty;

    public int ApplicationId { get; set; }

    public virtual JobApplicationModel? Application { get; set; }

    public int CandidateId { get; set; }

    public int JobOpeningId { get; set; }

    public int RecommendationId { get; set; }

    public int? TemplateId { get; set; }

    public OfferStatus Status { get; set; } = OfferStatus.Draft;

    /// <summary>Version shown / acted on (the latest one).</summary>
    public int CurrentVersionNo { get; set; } = 1;

    public DateTime? SentAt { get; set; }

    public DateTime? ViewedAt { get; set; }

    public DateTime? RespondedAt { get; set; }

    /// <summary>Acceptance evidence: name typed by the candidate, IP, browser.</summary>
    [StringLength(150)]
    public string? AcceptedName { get; set; }

    [StringLength(60)]
    public string? AcceptedIp { get; set; }

    [StringLength(300)]
    public string? AcceptedUserAgent { get; set; }

    [StringLength(1000)]
    public string? ResponseReason { get; set; }

    /// <summary>Last negotiation request of the candidate (copied to the next version).</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal? NegotiationRequestedSalary { get; set; }

    public virtual ICollection<JobOfferVersionModel> Versions { get; set; } = new List<JobOfferVersionModel>();
}

/// <summary>One version of the offer terms. Approved through the workflow ("JobOffers"); an approved version is read only.</summary>
public class JobOfferVersionModel : BaseModel
{
    public int OfferId { get; set; }

    public virtual JobOfferModel? Offer { get; set; }

    public int VersionNo { get; set; } = 1;

    public OfferVersionStatus Status { get; set; } = OfferVersionStatus.Draft;

    public int? BranchId { get; set; }

    [StringLength(50)]
    public string DepartmentCode { get; set; } = string.Empty;

    [StringLength(120)]
    public string JobTitle { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Grade { get; set; }

    public int? ReportingManagerId { get; set; }

    public EmploymentType EmploymentType { get; set; } = EmploymentType.FullTime;

    [StringLength(150)]
    public string? WorkLocation { get; set; }

    public DateTime? JoiningDate { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal BasicSalary { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal HousingAllowance { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TransportationAllowance { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal OtherAllowances { get; set; }

    /// <summary>Basic + allowances (monthly).</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal GrossSalary { get; set; }

    [StringLength(2000)]
    public string? Benefits { get; set; }

    public int? ProbationMonths { get; set; }

    public int? ContractDurationMonths { get; set; }

    [StringLength(150)]
    public string? WorkingHours { get; set; }

    public DateTime? ExpiryDate { get; set; }

    /// <summary>Gross over the requisition / opening range (usable in workflow conditions).</summary>
    public bool IsAboveRange { get; set; }

    [StringLength(1000)]
    public string? ChangeReason { get; set; }

    /// <summary>Negotiation request of the candidate that led to this version.</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal? CandidateRequestedSalary { get; set; }

    [StringLength(1000)]
    public string? NegotiationNote { get; set; }

    public int? WorkflowInstanceId { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public int? ApprovedBy { get; set; }

    /// <summary>Letter rendered when the version is approved (kept as sent, even if the template changes).</summary>
    public string? LetterHtmlEn { get; set; }

    public string? LetterHtmlAr { get; set; }
}
