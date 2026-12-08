using System;
using System.Collections.Generic;
using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.Recruitment;

// =====================================================================================
//  Shared
// =====================================================================================

public class RecPagedFilter
{
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public string? Search { get; set; }
}

public class RecReasonDto
{
    public string? Reason { get; set; }
}

public class LookupItemDto
{
    public string Value { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class UserLookupDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? JobName { get; set; }
    public string? DepartmentCode { get; set; }
}

public class RecLookupsDto
{
    public List<LookupItemDto> Branches { get; set; } = new();
    public List<LookupItemDto> Departments { get; set; } = new();
    public List<string> JobTitles { get; set; } = new();
    public List<UserLookupDto> Recruiters { get; set; } = new();
}

public class RecAuditDto
{
    public string Action { get; set; } = string.Empty;
    public string? FromStatus { get; set; }
    public string? ToStatus { get; set; }
    public string? Reason { get; set; }
    public string? ByName { get; set; }
    public bool ByCandidate { get; set; }
    public DateTime At { get; set; }
}

public class RecFileDto
{
    public int Id { get; set; }
    public RecruitmentFileCategory Category { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; }
}

public class WorkflowStepViewDto
{
    public int StepOrder { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? AssignedTo { get; set; }
    public string? ActionBy { get; set; }
    public string? OnBehalfOf { get; set; }
    public string? Comment { get; set; }
    public DateTime? ActionDate { get; set; }
}

// =====================================================================================
//  Manpower planning
// =====================================================================================

public class ManpowerPlanListDto
{
    public int Id { get; set; }
    public string PlanNumber { get; set; } = string.Empty;
    public int FiscalYear { get; set; }
    public string Title { get; set; } = string.Empty;
    public ManpowerPlanStatus Status { get; set; }
    public int LinesCount { get; set; }
    public int ApprovedHeadcount { get; set; }
    public decimal Budget { get; set; }
}

public class ManpowerPlanDto : ManpowerPlanListDto
{
    public string? Justification { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public List<ManpowerPlanLineDto> Lines { get; set; } = new();
    public List<RecFileDto> Files { get; set; } = new();
}

public class ManpowerPlanLineDto
{
    public int Id { get; set; }
    public int? BranchId { get; set; }
    public string? BranchName { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string? Section { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string? Grade { get; set; }
    public int ApprovedHeadcount { get; set; }
    public int PlannedHires { get; set; }
    public decimal Budget { get; set; }
    public string? CostCenter { get; set; }
    public HiringNeedReason NeedReason { get; set; }
    public string? Notes { get; set; }

    // calculated
    /// <summary>Active employees today in this department + job (+ branch).</summary>
    public int CurrentHeadcount { get; set; }
    /// <summary>Open vacancies of requisitions pending / approved on this line.</summary>
    public int CommittedVacancies { get; set; }
    /// <summary>Approved - current (the gap).</summary>
    public int Gap { get; set; }
    /// <summary>Approved - current - committed (what new requisitions can still ask).</summary>
    public int Available { get; set; }
    public decimal CommittedCost { get; set; }
    public decimal AvailableBudget { get; set; }
}

public class SaveManpowerPlanDto
{
    public int Id { get; set; }
    public int FiscalYear { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Justification { get; set; }
    public List<ManpowerPlanLineDto> Lines { get; set; } = new();
}

// =====================================================================================
//  Requisitions
// =====================================================================================

public class RequisitionFilterDto : RecPagedFilter
{
    public RequisitionStatus? Status { get; set; }
    public string? DepartmentCode { get; set; }
    /// <summary>Only the requisitions I created or where I am the hiring manager.</summary>
    public bool Mine { get; set; }
    /// <summary>Approved requisitions that still have vacancies without an opening.</summary>
    public bool OpenForOpenings { get; set; }
}

public class RequisitionListDto
{
    public int Id { get; set; }
    public string RequisitionNumber { get; set; } = string.Empty;
    public RequisitionStatus Status { get; set; }
    public RequisitionType RequestType { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string? BranchName { get; set; }
    public int Vacancies { get; set; }
    public int FilledCount { get; set; }
    public int VacanciesWithoutOpening { get; set; }
    public BudgetCheckStatus BudgetStatus { get; set; }
    public bool IsBudgetException { get; set; }
    public string? HiringManagerName { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ExpectedJoiningDate { get; set; }
}

public class SaveRequisitionDto
{
    public int Id { get; set; }
    public RequisitionType RequestType { get; set; }
    public EmploymentType EmploymentType { get; set; }
    public int? BranchId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string? Section { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string? Grade { get; set; }
    public int? HiringManagerId { get; set; }
    public int? ReportingToId { get; set; }
    public int Vacancies { get; set; } = 1;
    public int? ReplacedEmployeeId { get; set; }
    public string? ReplacementReason { get; set; }
    public DateTime? ExpectedJoiningDate { get; set; }
    public string? WorkLocation { get; set; }
    public string? WorkingSchedule { get; set; }
    public string? JobDescription { get; set; }
    public string? Responsibilities { get; set; }
    public string? Qualifications { get; set; }
    public int? MinExperienceYears { get; set; }
    public string? Experience { get; set; }
    public string? Skills { get; set; }
    public string? Certifications { get; set; }
    public string? Languages { get; set; }
    public decimal? SalaryFrom { get; set; }
    public decimal? SalaryTo { get; set; }
    public decimal? Allowances { get; set; }
    public string? CostCenter { get; set; }
    public string? ExceptionJustification { get; set; }
}

public class RequisitionDto : SaveRequisitionDto
{
    public string RequisitionNumber { get; set; } = string.Empty;
    public RequisitionStatus Status { get; set; }
    public string? BranchName { get; set; }
    public string? DepartmentName { get; set; }
    public string? HiringManagerName { get; set; }
    public string? ReportingToName { get; set; }
    public string? ReplacedEmployeeName { get; set; }
    public decimal EstimatedCost { get; set; }
    public BudgetCheckStatus BudgetStatus { get; set; }
    public bool IsBudgetException { get; set; }
    public RequisitionBudgetCheckDto? BudgetCheck { get; set; }
    public int FilledCount { get; set; }
    public int VacanciesWithoutOpening { get; set; }
    public int CreatedBy { get; set; }
    public string? CreatedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? LastDecisionReason { get; set; }
    public int? WorkflowInstanceId { get; set; }

    // what the current user can do
    public bool CanEdit { get; set; }
    public bool CanSubmit { get; set; }
    public bool CanCancel { get; set; }
    public bool CanClose { get; set; }
    public bool CanCreateOpening { get; set; }

    public List<WorkflowStepViewDto> WorkflowSteps { get; set; } = new();
    public List<RecAuditDto> History { get; set; } = new();
    public List<RecFileDto> Files { get; set; } = new();
    public List<JobOpeningListDto> Openings { get; set; } = new();
}

public class RequisitionBudgetCheckDto
{
    public BudgetCheckStatus Status { get; set; }
    public int? PlanLineId { get; set; }
    public string? PlanNumber { get; set; }
    public int ApprovedHeadcount { get; set; }
    public int CurrentHeadcount { get; set; }
    public int CommittedVacancies { get; set; }
    public int Available { get; set; }
    public decimal Budget { get; set; }
    public decimal CommittedCost { get; set; }
    public decimal AvailableBudget { get; set; }
    public decimal RequestedCost { get; set; }
    public bool NeedsException => Status is BudgetCheckStatus.OverHeadcount or BudgetCheckStatus.OverBudget or BudgetCheckStatus.OverHeadcountAndBudget;
}

// =====================================================================================
//  Job openings
// =====================================================================================

public class JobOpeningFilterDto : RecPagedFilter
{
    public JobOpeningStatus? Status { get; set; }
    public int? RequisitionId { get; set; }
    public bool Mine { get; set; }
}

public class JobOpeningListDto
{
    public int Id { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? TitleAr { get; set; }
    public JobOpeningStatus Status { get; set; }
    public string? RequisitionNumber { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string? BranchName { get; set; }
    public EmploymentType EmploymentType { get; set; }
    public int Vacancies { get; set; }
    public int HiredCount { get; set; }
    public int ApplicationsCount { get; set; }
    public int NewApplicationsCount { get; set; }
    public string? RecruiterName { get; set; }
    public string? HiringManagerName { get; set; }
    public DateTime? PublishDate { get; set; }
    public DateTime? CloseDate { get; set; }
    public bool IsPublic { get; set; }
}

public class SaveJobOpeningDto
{
    public int Id { get; set; }
    public int? RequisitionId { get; set; }
    /// <summary>BR-01 exception: opening without an approved requisition (admin / hr only).</summary>
    public bool IsWithoutRequisition { get; set; }
    public string? ExceptionReason { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? TitleAr { get; set; }
    public int? BranchId { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public EmploymentType EmploymentType { get; set; }
    public string? WorkLocation { get; set; }
    public int Vacancies { get; set; } = 1;
    public int? RecruiterId { get; set; }
    public int? HiringManagerId { get; set; }
    public string? Description { get; set; }
    public string? DescriptionAr { get; set; }
    public string? Requirements { get; set; }
    public int? MinExperienceYears { get; set; }
    public bool ShowSalary { get; set; }
    public decimal? SalaryFrom { get; set; }
    public decimal? SalaryTo { get; set; }
    public bool IsPublic { get; set; } = true;
    public DateTime? PublishDate { get; set; }
    public DateTime? CloseDate { get; set; }
    /// <summary>Batch 2: screening template (null = default).</summary>
    public int? ScreeningTemplateId { get; set; }
}

public class JobOpeningDto : SaveJobOpeningDto
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public JobOpeningStatus Status { get; set; }
    public string? RequisitionNumber { get; set; }
    public string? BranchName { get; set; }
    public string? DepartmentName { get; set; }
    public string? RecruiterName { get; set; }
    public string? HiringManagerName { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int HiredCount { get; set; }
    /// <summary>Relative link of the careers portal page.</summary>
    public string? PortalPath { get; set; }
    public bool CanEdit { get; set; }
    public bool CanManage { get; set; }
    public List<JobOpeningChannelDto> Channels { get; set; } = new();
    public Dictionary<string, int> ApplicationsByStage { get; set; } = new();
    public List<RecAuditDto> History { get; set; } = new();
}

public class JobOpeningChannelDto
{
    public int Id { get; set; }
    public PostingChannel Channel { get; set; }
    public string? Url { get; set; }
    public string? CampaignCode { get; set; }
    public DateTime? PostedAt { get; set; }
    public DateTime? EndedAt { get; set; }
}

public class ExtendJobOpeningDto
{
    public DateTime CloseDate { get; set; }
    public string? Reason { get; set; }
}

// =====================================================================================
//  Candidates
// =====================================================================================

public class CandidateFilterDto : RecPagedFilter
{
    public CandidateSource? Source { get; set; }
}

public class CandidateListDto
{
    public int Id { get; set; }
    public string CandidateNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public string? CurrentJobTitle { get; set; }
    public decimal? TotalExperienceYears { get; set; }
    public string? City { get; set; }
    public CandidateSource Source { get; set; }
    public int ApplicationsCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>Profile fields (used by HR and by the candidate on the portal).</summary>
public class CandidateProfileDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Nationality { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string? CurrentJobTitle { get; set; }
    public string? CurrentEmployer { get; set; }
    public decimal? TotalExperienceYears { get; set; }
    public decimal? ExpectedSalary { get; set; }
    public int? NoticePeriodDays { get; set; }
    public DateTime? AvailabilityDate { get; set; }
    public string? LinkedInUrl { get; set; }
    public CandidateSource Source { get; set; }
    public List<CandidateEducationDto> Educations { get; set; } = new();
    public List<CandidateExperienceDto> Experiences { get; set; } = new();
    public List<CandidateSkillDto> Skills { get; set; } = new();
}

public class CandidateDto : CandidateProfileDto
{
    public string CandidateNumber { get; set; } = string.Empty;
    public DateTime? ConsentAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool HasCv { get; set; }
    public List<RecFileDto> Files { get; set; } = new();
    public List<ApplicationListDto> Applications { get; set; } = new();
    public List<CandidateListDto> PossibleDuplicates { get; set; } = new();
}

public class CandidateEducationDto
{
    public string Degree { get; set; } = string.Empty;
    public string? University { get; set; }
    public string? Major { get; set; }
    public int? GraduationYear { get; set; }
    public string? Gpa { get; set; }
}

public class CandidateExperienceDto
{
    public string Company { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? Responsibilities { get; set; }
    public string? ReasonForLeaving { get; set; }
}

public class CandidateSkillDto
{
    public CandidateSkillKind Kind { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Level { get; set; }
    public string? Issuer { get; set; }
    public DateTime? ExpiresOn { get; set; }
}

public class AddApplicationDto
{
    public int CandidateId { get; set; }
    public int JobOpeningId { get; set; }
    public CandidateSource Source { get; set; } = CandidateSource.Manual;
    public int? ReferredByUserId { get; set; }
    public string? Note { get; set; }
}

// =====================================================================================
//  Applications
// =====================================================================================

public class ApplicationFilterDto : RecPagedFilter
{
    public int? JobOpeningId { get; set; }
    public ApplicationStage? Stage { get; set; }
    public CandidateSource? Source { get; set; }
    /// <summary>Exclude Rejected / Withdrawn.</summary>
    public bool ActiveOnly { get; set; }
    public string? SortBy { get; set; }
    public bool SortDesc { get; set; } = true;
}

public class ApplicationListDto
{
    public int Id { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public int CandidateId { get; set; }
    public string CandidateName { get; set; } = string.Empty;
    public string? CandidateEmail { get; set; }
    public string? CandidateMobile { get; set; }
    public string? CurrentJobTitle { get; set; }
    public decimal? TotalExperienceYears { get; set; }
    public int JobOpeningId { get; set; }
    public string JobReference { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public ApplicationStage Stage { get; set; }
    public CandidateSource Source { get; set; }
    public DateTime AppliedAt { get; set; }
    public DateTime StageChangedAt { get; set; }
    public decimal? ExpectedSalary { get; set; }
}

public class ApplicationDto : ApplicationListDto
{
    public string? CoverLetter { get; set; }
    public string? CampaignCode { get; set; }
    public string? ReferredByName { get; set; }
    public string? LastStageReason { get; set; }
    public ApplicationStage? PreviousStage { get; set; }
    public CandidateDto? Candidate { get; set; }
    public List<ApplicationStage> AllowedStages { get; set; } = new();
    public List<ApplicationNoteDto> Notes { get; set; } = new();
    public List<RecAuditDto> History { get; set; } = new();
    public bool CanManage { get; set; }

    // batch 2 links
    public decimal? ScreeningScore { get; set; }
    public int? RecommendationId { get; set; }
    public HiringRecommendationStatus? RecommendationStatus { get; set; }
    public int? OfferId { get; set; }
    public OfferStatus? OfferStatus { get; set; }
    /// <summary>Panel member viewing the application (not team / hiring manager).</summary>
    public bool IsPanelOnly { get; set; }
}

public class ChangeStageDto
{
    public List<int> ApplicationIds { get; set; } = new();
    public ApplicationStage Stage { get; set; }
    public string? Reason { get; set; }
    /// <summary>Batch 3: send the (generic) rejection e-mail when the stage is Rejected.</summary>
    public bool NotifyCandidate { get; set; }
}

public class BulkResultDto
{
    public int Succeeded { get; set; }
    public List<string> Errors { get; set; } = new();
}

public class ApplicationNoteDto
{
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public ApplicationNoteVisibility Visibility { get; set; }
    public string? ByName { get; set; }
    public DateTime At { get; set; }
}

public class AddNoteDto
{
    public string Text { get; set; } = string.Empty;
    public ApplicationNoteVisibility Visibility { get; set; } = ApplicationNoteVisibility.RecruitmentTeam;
}

// =====================================================================================
//  Careers portal
// =====================================================================================

public class PortalCompanyDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
}

public class PortalJobFilterDto : RecPagedFilter
{
    public string? DepartmentCode { get; set; }
    public int? BranchId { get; set; }
    public EmploymentType? EmploymentType { get; set; }
}

public class PortalJobDto
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? TitleAr { get; set; }
    public string? DepartmentName { get; set; }
    public string? BranchName { get; set; }
    public string? WorkLocation { get; set; }
    public EmploymentType EmploymentType { get; set; }
    public int? MinExperienceYears { get; set; }
    public decimal? SalaryFrom { get; set; }
    public decimal? SalaryTo { get; set; }
    public DateTime? PublishDate { get; set; }
    public DateTime? CloseDate { get; set; }
    public string? Description { get; set; }
    public string? DescriptionAr { get; set; }
    public string? Requirements { get; set; }
    /// <summary>Set when a candidate is logged in.</summary>
    public bool AlreadyApplied { get; set; }
}

public class PortalFiltersDto
{
    public List<LookupItemDto> Departments { get; set; } = new();
    public List<LookupItemDto> Branches { get; set; } = new();
}

public class RequestCodeDto
{
    public string Email { get; set; } = string.Empty;
    public string? Lang { get; set; }
}

public class VerifyCodeDto
{
    public string Email { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class CandidateLoginResultDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int CandidateId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? FullName { get; set; }
    public bool ProfileCompleted { get; set; }
}

public class PortalApplyDto
{
    public string JobReference { get; set; } = string.Empty;
    public string? CoverLetter { get; set; }
    public bool AcceptPrivacyPolicy { get; set; }
    public string? CampaignCode { get; set; }
}

/// <summary>Application as the candidate sees it (no internal stage names, notes or scores).</summary>
public class PortalApplicationDto
{
    public int Id { get; set; }
    public string ApplicationNumber { get; set; } = string.Empty;
    public string JobReference { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string? JobTitleAr { get; set; }
    public DateTime AppliedAt { get; set; }
    /// <summary>Submitted | InReview | Interview | Offer | Hired | NotSelected | Withdrawn | OnHold</summary>
    public string PublicStatus { get; set; } = string.Empty;
    public DateTime StatusDate { get; set; }
    public bool CanWithdraw { get; set; }
    /// <summary>Batch 2: upcoming / past interviews and the offer sent to the candidate.</summary>
    public List<PortalInterviewDto> Interviews { get; set; } = new();
    public int? OfferId { get; set; }
    public OfferStatus? OfferStatus { get; set; }
}
