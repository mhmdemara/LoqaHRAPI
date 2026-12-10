using System;
using System.Collections.Generic;
using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.Recruitment;

// =====================================================================================
//  Batch 3: pre-employment, hiring + ERP, onboarding, talent pool, message templates, reports
// =====================================================================================

// ------------------------------------------------------------------ pre-employment

public class PreEmploymentTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public EmploymentType? EmploymentType { get; set; }
    public string? DepartmentCode { get; set; }
    public List<PreEmploymentTemplateItemDto> Items { get; set; } = new();
}

public class PreEmploymentTemplateItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public PreEmploymentItemType Type { get; set; }
    public RecruitmentFileCategory? Category { get; set; }
    public bool IsMandatory { get; set; } = true;
    public bool CandidateUploads { get; set; } = true;
    public bool RequiresExpiry { get; set; }
    public string? Instructions { get; set; }
    public int SortOrder { get; set; }
}

public class PreEmploymentItemDto : PreEmploymentTemplateItemDto
{
    public int ApplicationId { get; set; }
    public PreEmploymentItemStatus Status { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public string? ReviewedByName { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? RejectReason { get; set; }
    public string? Notes { get; set; }
    public List<RecFileDto> Files { get; set; } = new();
}

public class PreEmploymentDto
{
    public int ApplicationId { get; set; }
    public bool Started { get; set; }
    public int Total { get; set; }
    public int Done { get; set; }
    public int MandatoryTotal { get; set; }
    public int MandatoryDone { get; set; }
    /// <summary>BR-12: every mandatory item verified (or waived when optional) and none expired.</summary>
    public bool Complete { get; set; }
    public bool CanManage { get; set; }
    public List<PreEmploymentItemDto> Items { get; set; } = new();
    public List<RecAuditDto> History { get; set; } = new();
}

public class ReviewItemDto
{
    /// <summary>UnderReview | Verified | Rejected | Waived | Pending</summary>
    public PreEmploymentItemStatus Status { get; set; }
    public DateTime? ExpiryDate { get; set; }
    public string? Reason { get; set; }
    public string? Notes { get; set; }
}

public class AddPreEmploymentItemDto : PreEmploymentTemplateItemDto
{
    public int ApplicationId { get; set; }
}

public class PortalPreEmploymentDto
{
    public int ApplicationId { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string? JobTitleAr { get; set; }
    public int Total { get; set; }
    public int Done { get; set; }
    public bool Complete { get; set; }
    public List<PreEmploymentItemDto> Items { get; set; } = new();
}

// ------------------------------------------------------------------ hiring + ERP

public class HiringDto
{
    public int Id { get; set; }

    /// <summary>Salary by salary code, copied from the accepted offer (basic first).</summary>
    public List<LoqaHR.Dtos.Employee.SalaryLineDto> SalaryLines { get; set; } = new();
    public string? HireNumber { get; set; }
    public int ApplicationId { get; set; }
    public int CandidateId { get; set; }
    public int OfferId { get; set; }
    public string? OfferNumber { get; set; }
    public int JobOpeningId { get; set; }
    public string? JobReference { get; set; }
    public HiringStatus Status { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? NationalId { get; set; }
    public string? Nationality { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public int? BranchId { get; set; }
    public string? BranchName { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string? Section { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string? Grade { get; set; }
    public int? ManagerId { get; set; }
    public string? ManagerName { get; set; }
    public string? CostCenter { get; set; }
    public DateTime? JoiningDate { get; set; }
    public DateTime? ActualJoiningDate { get; set; }
    public EmploymentType EmploymentType { get; set; }
    public decimal BasicSalary { get; set; }
    public decimal HousingAllowance { get; set; }
    public decimal TransportationAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal GrossSalary { get; set; }
    public string? ContractReference { get; set; }
    public string? EmployeeNumber { get; set; }
    public int Attempts { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public string? LastError { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CancelReason { get; set; }
    public string IntegrationMode { get; set; } = "None";
    public bool PreEmploymentComplete { get; set; }
    public List<string> Missing { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public bool CanEdit { get; set; }
    public bool CanSubmit { get; set; }
    public bool CanRetry { get; set; }
    public bool CanCancel { get; set; }
    public bool CanCompleteManually { get; set; }
    public int? OnboardingPlanId { get; set; }
    public List<HiringSyncLogDto> Logs { get; set; } = new();
    public List<RecAuditDto> History { get; set; } = new();
}

public class HiringListDto
{
    public int Id { get; set; }
    public string HireNumber { get; set; } = string.Empty;
    public int ApplicationId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public HiringStatus Status { get; set; }
    public DateTime JoiningDate { get; set; }
    public string? EmployeeNumber { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class HiringFilterDto : RecPagedFilter
{
    public HiringStatus? Status { get; set; }
}

public class HiringSyncLogDto
{
    public ErpSyncDirection Direction { get; set; }
    public bool Success { get; set; }
    public int? HttpStatus { get; set; }
    public string? Message { get; set; }
    public int DurationMs { get; set; }
    public DateTime At { get; set; }
}

/// <summary>What HR completes before sending (salary / job come from the approved offer and are not editable).</summary>
public class SaveHiringDto
{
    public int ApplicationId { get; set; }
    public string? NationalId { get; set; }
    public string? Nationality { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? Section { get; set; }
    public string? CostCenter { get; set; }
    public int? ManagerId { get; set; }
    public DateTime? JoiningDate { get; set; }
    public string? ContractReference { get; set; }
}

public class CompleteHiringDto
{
    public string? EmployeeNumber { get; set; }
}

/// <summary>Payload read by the ERP (pull) or sent to it (push). Only approved data (section 14).</summary>
public class ErpEmployeeDto
{
    /// <summary>Salary by salary code (the fixed amounts are their totals).</summary>
    public List<ErpSalaryLineDto> SalaryLines { get; set; } = new();

    public string IdempotencyKey { get; set; } = string.Empty;
    public string HireNumber { get; set; } = string.Empty;
    public string CompanyCode { get; set; } = string.Empty;
    public int CandidateId { get; set; }
    public int ApplicationId { get; set; }
    public int OfferId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? NationalId { get; set; }
    public string? Nationality { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public int? BranchId { get; set; }
    public string? BranchName { get; set; }
    public string DepartmentCode { get; set; } = string.Empty;
    public string? Section { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string? Grade { get; set; }
    public string? ManagerEmployeeNumber { get; set; }
    public string? CostCenter { get; set; }
    public DateTime JoiningDate { get; set; }
    public string EmploymentType { get; set; } = string.Empty;
    public decimal BasicSalary { get; set; }
    public decimal HousingAllowance { get; set; }
    public decimal TransportationAllowance { get; set; }
    public decimal OtherAllowances { get; set; }
    public decimal GrossSalary { get; set; }
    public string? ContractReference { get; set; }
}

/// <summary>ERP answer: success + employee number, or an error message.</summary>
public class ErpAckDto
{
    public bool Success { get; set; }
    public string? EmployeeNumber { get; set; }
    public string? Error { get; set; }
}

// ------------------------------------------------------------------ onboarding

public class OnboardingTaskTemplateDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Description { get; set; }
    public OnboardingParty Party { get; set; }
    public OnboardingTaskCategory Category { get; set; }
    public TaskPriority Priority { get; set; } = TaskPriority.Normal;
    public int DueDaysFromJoining { get; set; }
    public bool IsMandatory { get; set; } = true;
    public int? BranchId { get; set; }
    public string? DepartmentCode { get; set; }
    public string? JobTitle { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}

public class PartyAssigneeDto
{
    public int Id { get; set; }
    public OnboardingParty Party { get; set; }
    public int UserId { get; set; }
    public string? UserName { get; set; }
    public int? BranchId { get; set; }
    public string? BranchName { get; set; }
}

public class OnboardingTaskDto
{
    public int Id { get; set; }
    public int PlanId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Description { get; set; }
    public OnboardingParty Party { get; set; }
    public OnboardingTaskCategory Category { get; set; }
    public int? AssigneeId { get; set; }
    public string? AssigneeName { get; set; }
    public DateTime DueDate { get; set; }
    public TaskPriority Priority { get; set; }
    public bool IsMandatory { get; set; }
    public OnboardingTaskStatus Status { get; set; }
    public string? Comment { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? CompletedByName { get; set; }
    public bool IsOverdue { get; set; }
    public bool CanUpdate { get; set; }
    // for "my tasks"
    public string? EmployeeName { get; set; }
    public string? JobTitle { get; set; }
    public DateTime? JoiningDate { get; set; }
    public List<RecFileDto> Files { get; set; } = new();
}

public class OnboardingPlanListDto
{
    public int Id { get; set; }
    public int ApplicationId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string? EmployeeNumber { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public string DepartmentCode { get; set; } = string.Empty;
    public DateTime JoiningDate { get; set; }
    public DateTime? ActualJoiningDate { get; set; }
    public OnboardingPlanStatus Status { get; set; }
    public int TasksTotal { get; set; }
    public int TasksDone { get; set; }
    public int Overdue { get; set; }
    public decimal Progress { get; set; }
    public string? ManagerName { get; set; }
}

public class OnboardingPlanDto : OnboardingPlanListDto
{
    public int HiringRecordId { get; set; }
    public int? BranchId { get; set; }
    public string? BranchName { get; set; }
    public int? ManagerId { get; set; }
    public DateTime? EmployeeConfirmedAt { get; set; }
    public DateTime? ManagerConfirmedAt { get; set; }
    public string? ManagerConfirmedByName { get; set; }
    public DateTime? HrConfirmedAt { get; set; }
    public string? HrConfirmedByName { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<string> Missing { get; set; } = new();
    public bool CanManage { get; set; }
    public bool CanManagerConfirm { get; set; }
    public List<OnboardingTaskDto> Tasks { get; set; } = new();
    public List<RecAuditDto> History { get; set; } = new();
}

public class OnboardingFilterDto : RecPagedFilter
{
    public OnboardingPlanStatus? Status { get; set; }
    public bool OverdueOnly { get; set; }
}

public class UpdateTaskDto
{
    public OnboardingTaskStatus Status { get; set; }
    public string? Comment { get; set; }
}

public class AddTaskDto : OnboardingTaskTemplateDto
{
    public int PlanId { get; set; }
    public int? AssigneeId { get; set; }
    public DateTime? DueDate { get; set; }
}

public class ConfirmJoiningDto
{
    public DateTime? ActualJoiningDate { get; set; }
}

public class PortalOnboardingDto
{
    public int PlanId { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public DateTime JoiningDate { get; set; }
    public DateTime? ActualJoiningDate { get; set; }
    public OnboardingPlanStatus Status { get; set; }
    public DateTime? EmployeeConfirmedAt { get; set; }
    public bool CanConfirm { get; set; }
    public List<OnboardingTaskDto> MyTasks { get; set; } = new();
}

// ------------------------------------------------------------------ talent pool

public class TalentFilterDto : RecPagedFilter
{
    public string? Skill { get; set; }
    public decimal? MinYears { get; set; }
    public decimal? MaxYears { get; set; }
    public string? City { get; set; }
    public string? Tag { get; set; }
    public CandidateSource? Source { get; set; }
    /// <summary>No application in progress.</summary>
    public bool AvailableOnly { get; set; }
    /// <summary>Reached at least the shortlist / final interview before (silver medalists).</summary>
    public bool PreviouslyShortlisted { get; set; }
    /// <summary>Retention period passed (candidates that can be anonymized).</summary>
    public bool RetentionDue { get; set; }
}

public class TalentListDto
{
    public int Id { get; set; }
    public string CandidateNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? CurrentJobTitle { get; set; }
    public decimal? TotalExperienceYears { get; set; }
    public string? City { get; set; }
    public CandidateSource Source { get; set; }
    public List<string> Tags { get; set; } = new();
    public List<string> Skills { get; set; } = new();
    public int ApplicationsCount { get; set; }
    public bool HasActiveApplication { get; set; }
    public string? LastJobTitle { get; set; }
    public ApplicationStage? LastStage { get; set; }
    public DateTime? LastActivityAt { get; set; }
    public decimal? BestScreeningScore { get; set; }
    public decimal? BestInterviewAverage { get; set; }
}

public class TalentProfileDto
{
    public int CandidateId { get; set; }
    public List<string> Tags { get; set; } = new();
    public List<ContactLogDto> Contacts { get; set; } = new();
    public List<TalentHistoryDto> History { get; set; } = new();
    public bool CanAnonymize { get; set; }
    public DateTime? LastActivityAt { get; set; }
    public bool RetentionDue { get; set; }
}

public class TalentHistoryDto
{
    public int ApplicationId { get; set; }
    public string JobReference { get; set; } = string.Empty;
    public string JobTitle { get; set; } = string.Empty;
    public ApplicationStage Stage { get; set; }
    public DateTime AppliedAt { get; set; }
    public decimal? ScreeningScore { get; set; }
    public decimal? InterviewAverage { get; set; }
    public string? LastReason { get; set; }
}

public class ContactLogDto
{
    public int Id { get; set; }
    public ContactChannel Channel { get; set; }
    public string Note { get; set; } = string.Empty;
    public DateTime ContactedAt { get; set; }
    public int? JobOpeningId { get; set; }
    public string? JobTitle { get; set; }
    public string? ByName { get; set; }
}

public class SetTagsDto
{
    public List<string> Tags { get; set; } = new();
}

public class TagCountDto
{
    public string Tag { get; set; } = string.Empty;
    public int Count { get; set; }
}

// ------------------------------------------------------------------ message templates

public class MessageTemplateDto
{
    public string EventKey { get; set; } = string.Empty;
    public string SubjectEn { get; set; } = string.Empty;
    public string SubjectAr { get; set; } = string.Empty;
    public string BodyEn { get; set; } = string.Empty;
    public string BodyAr { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    /// <summary>False = the built-in text is used.</summary>
    public bool IsCustom { get; set; }
    public List<string> Placeholders { get; set; } = new();
    public string Audience { get; set; } = "Candidate";
}

// ------------------------------------------------------------------ reports

public class ReportFilterDto
{
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
    public int? BranchId { get; set; }
    public string? DepartmentCode { get; set; }
    public int? JobOpeningId { get; set; }
    public int? RecruiterId { get; set; }
}

public class KeyCountDto
{
    public string Key { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class GroupStatsDto
{
    public string Key { get; set; } = string.Empty;
    public int Openings { get; set; }
    public int Vacancies { get; set; }
    public int Applications { get; set; }
    public int Hires { get; set; }
}

public class SourceStatsDto
{
    public CandidateSource Source { get; set; }
    public int Applications { get; set; }
    public int Shortlisted { get; set; }
    public int Offers { get; set; }
    public int Hires { get; set; }
    public decimal ShortlistRate { get; set; }
    public decimal HireRate { get; set; }
}

public class SlaStatsDto
{
    public ApplicationStage Stage { get; set; }
    public int TargetDays { get; set; }
    public decimal AverageDays { get; set; }
    public int Transitions { get; set; }
    public decimal WithinTargetRate { get; set; }
    /// <summary>Applications in this stage now, longer than the target.</summary>
    public int BreachingNow { get; set; }
}

public class RecruitmentDashboardDto
{
    public int OpenOpenings { get; set; }
    public int OpenVacancies { get; set; }
    public int PendingRequisitions { get; set; }
    public int ActiveApplications { get; set; }
    public int NewApplications { get; set; }
    public int UpcomingInterviews { get; set; }
    public int OffersPending { get; set; }
    public int Hires { get; set; }
    public decimal? OfferAcceptanceRate { get; set; }
    public decimal? AvgTimeToFillDays { get; set; }
    public decimal? AvgTimeToHireDays { get; set; }
    public decimal? OnboardingProgress { get; set; }
    public int OnboardingOverdueTasks { get; set; }
    public int IntegrationFailures { get; set; }
    public List<KeyCountDto> ApplicantsByStage { get; set; } = new();
    public List<KeyCountDto> OffersByStatus { get; set; } = new();
    public List<KeyCountDto> HiresByMonth { get; set; } = new();
    public List<GroupStatsDto> ByDepartment { get; set; } = new();
    public List<GroupStatsDto> ByBranch { get; set; } = new();
    public List<SourceStatsDto> Sources { get; set; } = new();
    public List<SlaStatsDto> Sla { get; set; } = new();
    public List<InterviewListDto> NextInterviews { get; set; } = new();
}

/// <summary>Flat rows for Excel / PDF export (columns = keys of the first row).</summary>
public class ReportRowsDto
{
    public string Kind { get; set; } = string.Empty;
    public List<string> Columns { get; set; } = new();
    public List<Dictionary<string, object?>> Rows { get; set; } = new();
}

public class ErpSalaryLineDto
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsBasic { get; set; }
    public decimal Amount { get; set; }
}
