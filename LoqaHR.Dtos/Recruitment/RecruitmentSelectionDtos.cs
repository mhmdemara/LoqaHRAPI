using System;
using System.Collections.Generic;
using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.Recruitment;

// =====================================================================================
//  Batch 2: screening, interviews, assessments, selection, offers
// =====================================================================================

// ------------------------------------------------------------------ screening setup

public class ScreeningTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Description { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public decimal TotalWeight { get; set; }
    public int UsedBy { get; set; }
    public List<ScreeningCriterionDto> Criteria { get; set; } = new();
}

public class ScreeningCriterionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public ScreeningCriterionType Type { get; set; }
    public decimal Weight { get; set; }
    public int SortOrder { get; set; }
    public string? Hint { get; set; }
}

// ------------------------------------------------------------------ screening of an application

public class ScreeningFormDto
{
    public int ApplicationId { get; set; }
    public int? TemplateId { get; set; }
    public string? TemplateName { get; set; }
    public bool Saved { get; set; }
    public decimal TotalScore { get; set; }
    public ScreeningRecommendation? Recommendation { get; set; }
    public string? Notes { get; set; }
    public string? ScoredByName { get; set; }
    public DateTime? ScoredAt { get; set; }
    public bool CanEdit { get; set; }
    public List<ScreeningLineDto> Lines { get; set; } = new();
}

public class ScreeningLineDto
{
    public int? CriterionId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public ScreeningCriterionType Type { get; set; }
    public decimal Weight { get; set; }
    public string? Hint { get; set; }
    public int? Score { get; set; }
    public string? Comment { get; set; }
    /// <summary>Assistive suggestion from the profile (never a decision).</summary>
    public int? SuggestedScore { get; set; }
    /// <summary>Why: "4 years of experience, 3 required" ... (source data shown to the user).</summary>
    public string? SuggestionReason { get; set; }
    public string? SuggestionReasonAr { get; set; }
}

public class SaveScreeningDto
{
    public int ApplicationId { get; set; }
    public List<ScreeningScoreInputDto> Scores { get; set; } = new();
    public ScreeningRecommendation Recommendation { get; set; }
    public string? Notes { get; set; }
    /// <summary>Also move the application: Shortlist -> Shortlisted, Hold -> OnHold, Reject -> Rejected (reason = notes).</summary>
    public bool ApplyToStage { get; set; }
    /// <summary>Batch 3: rejection e-mail when the recommendation Reject is applied.</summary>
    public bool NotifyCandidate { get; set; }
}

public class ScreeningScoreInputDto
{
    public int? CriterionId { get; set; }
    public int Score { get; set; }
    public string? Comment { get; set; }
}

// ------------------------------------------------------------------ interviews

public class InterviewListDto
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public string? ApplicationNumber { get; set; }
    public string? CandidateName { get; set; }
    public int JobOpeningId { get; set; }
    public string? JobTitle { get; set; }
    public int Round { get; set; }
    public InterviewType Type { get; set; }
    public InterviewMode Mode { get; set; }
    public InterviewStatus Status { get; set; }
    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; }
    public string? Location { get; set; }
    public string? MeetingUrl { get; set; }
    public int PanelCount { get; set; }
    public int SubmittedEvaluations { get; set; }
    public int RequiredEvaluations { get; set; }
    public decimal? AverageScore { get; set; }
    /// <summary>For "my interviews": the evaluation of the current user.</summary>
    public EvaluationStatus? MyEvaluationStatus { get; set; }
    public PanelRole? MyRole { get; set; }
}

public class InterviewDto : InterviewListDto
{
    public string? CandidateNotes { get; set; }
    public string? StatusReason { get; set; }
    public int RescheduleCount { get; set; }
    public List<PanelMemberDto> Panel { get; set; } = new();
    public List<EvaluationDto> Evaluations { get; set; } = new();
    public bool CanManage { get; set; }
    public bool CanEvaluate { get; set; }
    public string? IcsUrl { get; set; }
}

public class PanelMemberDto
{
    public int UserId { get; set; }
    public string? Name { get; set; }
    public string? JobName { get; set; }
    public PanelRole Role { get; set; }
    public bool EvaluationRequired { get; set; } = true;
}

public class ScheduleInterviewDto
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public InterviewType Type { get; set; }
    public InterviewMode Mode { get; set; }
    /// <summary>UTC (the browser sends an ISO date with its offset).</summary>
    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; } = 60;
    public string? Location { get; set; }
    public string? MeetingUrl { get; set; }
    public string? CandidateNotes { get; set; }
    public List<PanelMemberDto> Panel { get; set; } = new();
    /// <summary>Reason when an existing interview is moved (reschedule).</summary>
    public string? Reason { get; set; }
    public bool NotifyCandidate { get; set; } = true;
}

public class InterviewStatusDto
{
    /// <summary>Completed | Cancelled | NoShow</summary>
    public InterviewStatus Status { get; set; }
    public string? Reason { get; set; }
}

public class EvaluationDto
{
    public int Id { get; set; }
    public int InterviewId { get; set; }
    public int EvaluatorId { get; set; }
    public string? EvaluatorName { get; set; }
    public EvaluationStatus Status { get; set; }
    public int? TechnicalKnowledge { get; set; }
    public int? Communication { get; set; }
    public int? ProblemSolving { get; set; }
    public int? RelevantExperience { get; set; }
    public int? JobFit { get; set; }
    public decimal? AverageScore { get; set; }
    public InterviewRecommendation? Recommendation { get; set; }
    public string? Strengths { get; set; }
    public string? Concerns { get; set; }
    public string? Comments { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public bool EditedByAdmin { get; set; }
}

public class SaveInterviewEvaluationDto
{
    public int InterviewId { get; set; }
    /// <summary>HR editing someone else's evaluation (0 = me).</summary>
    public int EvaluatorId { get; set; }
    public int? TechnicalKnowledge { get; set; }
    public int? Communication { get; set; }
    public int? ProblemSolving { get; set; }
    public int? RelevantExperience { get; set; }
    public int? JobFit { get; set; }
    public InterviewRecommendation? Recommendation { get; set; }
    public string? Strengths { get; set; }
    public string? Concerns { get; set; }
    public string? Comments { get; set; }
    public bool Submit { get; set; }
    /// <summary>Required when HR changes a submitted evaluation.</summary>
    public string? Reason { get; set; }
}

/// <summary>Evaluation page of a panel member: the interview, the candidate summary and his evaluation.</summary>
public class EvaluationFormDto
{
    public InterviewDto Interview { get; set; } = new();
    public EvaluationDto Evaluation { get; set; } = new();
    public CandidateProfileDto? Candidate { get; set; }
    public List<RecFileDto> CandidateFiles { get; set; } = new();
    public bool ReadOnly { get; set; }
}

// ------------------------------------------------------------------ assessments

public class AssessmentDto
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public AssessmentType Type { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Provider { get; set; }
    public DateTime? ScheduledAt { get; set; }
    public AssessmentStatus Status { get; set; }
    public decimal? Score { get; set; }
    public decimal? MaxScore { get; set; }
    public AssessmentResult Result { get; set; }
    public string? Notes { get; set; }
    public List<RecFileDto> Files { get; set; } = new();
}

// ------------------------------------------------------------------ selection

/// <summary>One line of the comparison of the candidates of an opening.</summary>
public class CandidateComparisonDto
{
    public int ApplicationId { get; set; }
    public int CandidateId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public string? CurrentJobTitle { get; set; }
    public ApplicationStage Stage { get; set; }
    public decimal? ScreeningScore { get; set; }
    public ScreeningRecommendation? ScreeningRecommendation { get; set; }
    public int InterviewsDone { get; set; }
    public decimal? InterviewAverage { get; set; }
    public Dictionary<string, int> Recommendations { get; set; } = new();
    public int AssessmentsPassed { get; set; }
    public int AssessmentsFailed { get; set; }
    public decimal? TotalExperienceYears { get; set; }
    public decimal? ExpectedSalary { get; set; }
    public int? NoticePeriodDays { get; set; }
    public DateTime? AvailabilityDate { get; set; }
    /// <summary>Active recommendation of this application (if any).</summary>
    public HiringRecommendationStatus? RecommendationStatus { get; set; }
}

public class SelectionBoardDto
{
    public int JobOpeningId { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Vacancies { get; set; }
    public int HiredCount { get; set; }
    /// <summary>Vacancies without a pending / approved recommendation.</summary>
    public int OpenSlots { get; set; }
    public decimal? SalaryFrom { get; set; }
    public decimal? SalaryTo { get; set; }
    public bool CanManage { get; set; }
    public List<CandidateComparisonDto> Candidates { get; set; } = new();
    public List<HiringRecommendationDto> Recommendations { get; set; } = new();
}

public class HiringRecommendationDto
{
    public int Id { get; set; }
    public string RecommendationNumber { get; set; } = string.Empty;
    public int JobOpeningId { get; set; }
    public string? JobTitle { get; set; }
    public int ApplicationId { get; set; }
    public string? CandidateName { get; set; }
    public HiringRecommendationStatus Status { get; set; }
    public string Justification { get; set; } = string.Empty;
    public string? HrRecommendation { get; set; }
    public string? HiringManagerRecommendation { get; set; }
    public decimal? ProposedSalary { get; set; }
    public DateTime? ProposedJoiningDate { get; set; }
    public bool IsAboveRange { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public List<BackupCandidateDto> Backups { get; set; } = new();
    public List<WorkflowStepViewDto> WorkflowSteps { get; set; } = new();
    public int? OfferId { get; set; }
    public bool CanSubmit { get; set; }
    public bool CanCancel { get; set; }
    public bool CanCreateOffer { get; set; }
}

public class BackupCandidateDto
{
    public int ApplicationId { get; set; }
    public string? CandidateName { get; set; }
    public int Rank { get; set; }
}

public class SaveRecommendationDto
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public List<int> BackupApplicationIds { get; set; } = new();
    public string Justification { get; set; } = string.Empty;
    public string? HrRecommendation { get; set; }
    public string? HiringManagerRecommendation { get; set; }
    public decimal? ProposedSalary { get; set; }
    public DateTime? ProposedJoiningDate { get; set; }
    /// <summary>Save and send to the workflow in one call.</summary>
    public bool Submit { get; set; }
}

// ------------------------------------------------------------------ offers

public class OfferTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string BodyEn { get; set; } = string.Empty;
    public string BodyAr { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}

public class OfferListDto
{
    public int Id { get; set; }
    public string OfferNumber { get; set; } = string.Empty;
    public int ApplicationId { get; set; }
    public string? CandidateName { get; set; }
    public string? JobTitle { get; set; }
    public string? JobReference { get; set; }
    public OfferStatus Status { get; set; }
    public int CurrentVersionNo { get; set; }
    public decimal GrossSalary { get; set; }
    public DateTime? JoiningDate { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class OfferFilterDto : RecPagedFilter
{
    public OfferStatus? Status { get; set; }
    public int? JobOpeningId { get; set; }
}

public class OfferVersionInputDto
{
    public int? BranchId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string? Grade { get; set; }
    public int? ReportingManagerId { get; set; }
    public EmploymentType EmploymentType { get; set; }
    public string? WorkLocation { get; set; }
    public DateTime? JoiningDate { get; set; }
    public decimal BasicSalary { get; set; }
    public decimal HousingAllowance { get; set; }
    public decimal TransportationAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public string? Benefits { get; set; }
    public int? ProbationMonths { get; set; }
    public int? ContractDurationMonths { get; set; }
    public string? WorkingHours { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? ChangeReason { get; set; }

    /// <summary>
    /// Salary by salary code (one basic line required). When sent, the fixed amounts above are ignored and
    /// computed from the lines; null = use the fixed amounts (older clients).
    /// </summary>
    public List<LoqaHR.Dtos.Employee.SalaryLineInput>? SalaryLines { get; set; }
}

public class OfferVersionDto : OfferVersionInputDto
{
    /// <summary>The lines with code and name (basic first).</summary>
    public List<LoqaHR.Dtos.Employee.SalaryLineDto> Lines { get; set; } = new();

    public int Id { get; set; }
    public int VersionNo { get; set; }
    public OfferVersionStatus Status { get; set; }
    public decimal GrossSalary { get; set; }
    public bool IsAboveRange { get; set; }
    public string? BranchName { get; set; }
    public string? ReportingManagerName { get; set; }
    public decimal? CandidateRequestedSalary { get; set; }
    public string? NegotiationNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public List<WorkflowStepViewDto> WorkflowSteps { get; set; } = new();
}

public class OfferDto : OfferListDto
{
    public int CandidateId { get; set; }
    public int JobOpeningId { get; set; }
    public int RecommendationId { get; set; }
    public int? TemplateId { get; set; }
    public string? CandidateEmail { get; set; }
    public DateTime? ViewedAt { get; set; }
    public string? AcceptedName { get; set; }
    public string? AcceptedIp { get; set; }
    public string? ResponseReason { get; set; }
    public OfferVersionDto Current { get; set; } = new();
    public List<OfferVersionDto> Versions { get; set; } = new();
    public List<RecAuditDto> History { get; set; } = new();
    public List<RecFileDto> Files { get; set; } = new();
    public bool CanEdit { get; set; }
    public bool CanSubmit { get; set; }
    public bool CanSend { get; set; }
    public bool CanRevise { get; set; }
    public bool CanWithdraw { get; set; }
}

public class CreateOfferDto
{
    public int RecommendationId { get; set; }
    public int? TemplateId { get; set; }
}

public class SaveOfferDto
{
    public int OfferId { get; set; }
    public int? TemplateId { get; set; }
    public OfferVersionInputDto Terms { get; set; } = new();
}

/// <summary>Rendered letter (preview or the approved snapshot).</summary>
public class OfferLetterDto
{
    public string Language { get; set; } = "en";
    public string Html { get; set; } = string.Empty;
    public bool IsSnapshot { get; set; }
}

// ------------------------------------------------------------------ careers portal (candidate)

public class PortalOfferDto
{
    public int Id { get; set; }
    public List<LoqaHR.Dtos.Employee.SalaryLineDto> SalaryLines { get; set; } = new();
    public string OfferNumber { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string? JobTitleAr { get; set; }
    public OfferStatus Status { get; set; }
    public int VersionNo { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public DateTime? JoiningDate { get; set; }
    public decimal BasicSalary { get; set; }
    public decimal HousingAllowance { get; set; }
    public decimal TransportationAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal GrossSalary { get; set; }
    public string? LetterHtmlEn { get; set; }
    public string? LetterHtmlAr { get; set; }
    public bool CanRespond { get; set; }
    public string? CandidateName { get; set; }
    public DateTime? RespondedAt { get; set; }
}

public class OfferResponseDto
{
    /// <summary>Accept | Reject | Negotiate</summary>
    public string Action { get; set; } = string.Empty;
    /// <summary>Accept: full name typed by the candidate (must match the profile).</summary>
    public string? FullName { get; set; }
    public bool Confirm { get; set; }
    public string? Reason { get; set; }
    public decimal? RequestedSalary { get; set; }
}

public class PortalInterviewDto
{
    public int Id { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public InterviewType Type { get; set; }
    public InterviewMode Mode { get; set; }
    public InterviewStatus Status { get; set; }
    public DateTime ScheduledAt { get; set; }
    public int DurationMinutes { get; set; }
    public string? Location { get; set; }
    public string? MeetingUrl { get; set; }
    public string? Notes { get; set; }
    public string? IcsUrl { get; set; }
}
