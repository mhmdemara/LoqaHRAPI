using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.Recruitment;

// =====================================================================================
//  Batch 3: pre-employment, hiring record + ERP integration, onboarding, talent pool,
//  editable message templates. Users = AspNetUsers.Id, as in batches 1 and 2.
// =====================================================================================

// ------------------------------------------------------------------ pre-employment

/// <summary>Checklist template (documents + checks). Chosen by employment type / department, else the default one.</summary>
public class PreEmploymentTemplateModel : BaseModel
{
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(150)]
    public string? NameAr { get; set; }

    /// <summary>Used when no other template matches.</summary>
    public bool IsDefault { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Optional filters (null = any).</summary>
    public EmploymentType? EmploymentType { get; set; }

    [StringLength(50)]
    public string? DepartmentCode { get; set; }

    public virtual ICollection<PreEmploymentTemplateItemModel> Items { get; set; } = new List<PreEmploymentTemplateItemModel>();
}

public class PreEmploymentTemplateItemModel : BaseModel
{
    public int TemplateId { get; set; }

    public virtual PreEmploymentTemplateModel? Template { get; set; }

    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(150)]
    public string? NameAr { get; set; }

    public PreEmploymentItemType Type { get; set; }

    /// <summary>File category of the document (IdDocument, Passport, BankDetails...).</summary>
    public RecruitmentFileCategory? Category { get; set; }

    public bool IsMandatory { get; set; } = true;

    /// <summary>The candidate uploads it from the careers portal (else HR records it).</summary>
    public bool CandidateUploads { get; set; } = true;

    /// <summary>Expiry date asked at verification (ID, passport, license...).</summary>
    public bool RequiresExpiry { get; set; }

    [StringLength(500)]
    public string? Instructions { get; set; }

    public int SortOrder { get; set; }
}

/// <summary>Checklist line of one hire (copied from the template when the offer is accepted).</summary>
public class PreEmploymentItemModel : BaseModel
{
    public int ApplicationId { get; set; }

    public virtual JobApplicationModel? Application { get; set; }

    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(150)]
    public string? NameAr { get; set; }

    public PreEmploymentItemType Type { get; set; }

    public RecruitmentFileCategory? Category { get; set; }

    public bool IsMandatory { get; set; } = true;

    public bool CandidateUploads { get; set; } = true;

    public bool RequiresExpiry { get; set; }

    [StringLength(500)]
    public string? Instructions { get; set; }

    public PreEmploymentItemStatus Status { get; set; } = PreEmploymentItemStatus.Pending;

    public DateTime? ExpiryDate { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public int? ReviewedBy { get; set; }

    public DateTime? ReviewedAt { get; set; }

    [StringLength(1000)]
    public string? RejectReason { get; set; }

    /// <summary>Result of a reference / background check, verification notes.</summary>
    [StringLength(2000)]
    public string? Notes { get; set; }

    public int SortOrder { get; set; }
}

// ------------------------------------------------------------------ hiring + ERP

/// <summary>
/// Employee creation request sent to the HRMS / ERP (source of truth for employees).
/// One per application (unique). The IdempotencyKey never changes, so a retry can not create a second employee (BR-13).
/// </summary>
public class HiringRecordModel : BaseModel
{
    [StringLength(30)]
    public string HireNumber { get; set; } = string.Empty;

    public int ApplicationId { get; set; }

    public virtual JobApplicationModel? Application { get; set; }

    public int CandidateId { get; set; }

    public int OfferId { get; set; }

    public int JobOpeningId { get; set; }

    public int? RequisitionId { get; set; }

    public HiringStatus Status { get; set; } = HiringStatus.Draft;

    // ---- approved data sent to the ERP
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>National ID / Iqama. Never written to the logs.</summary>
    [StringLength(50)]
    public string? NationalId { get; set; }

    [StringLength(80)]
    public string? Nationality { get; set; }

    [StringLength(30)]
    public string? Mobile { get; set; }

    [StringLength(256)]
    public string? Email { get; set; }

    public DateTime? DateOfBirth { get; set; }

    public int? BranchId { get; set; }

    [StringLength(50)]
    public string DepartmentCode { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Section { get; set; }

    [StringLength(150)]
    public string JobTitle { get; set; } = string.Empty;

    [StringLength(50)]
    public string? Grade { get; set; }

    public int? ManagerId { get; set; }

    [StringLength(50)]
    public string? CostCenter { get; set; }

    public DateTime JoiningDate { get; set; }

    public DateTime? ActualJoiningDate { get; set; }

    public EmploymentType EmploymentType { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal BasicSalary { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal HousingAllowance { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TransportationAllowance { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal OtherAllowances { get; set; }

    [StringLength(100)]
    public string? ContractReference { get; set; }

    // ---- integration
    [StringLength(64)]
    public string IdempotencyKey { get; set; } = string.Empty;

    [StringLength(50)]
    public string? EmployeeNumber { get; set; }

    /// <summary>AspNetUsers.Id once the employee reached ESS (optional).</summary>
    public int? EmployeeUserId { get; set; }

    public int Attempts { get; set; }

    public DateTime? LastAttemptAt { get; set; }

    public DateTime? NextAttemptAt { get; set; }

    [StringLength(1000)]
    public string? LastError { get; set; }

    public DateTime? SentAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public int? CompletedBy { get; set; }

    [StringLength(1000)]
    public string? CancelReason { get; set; }
}

/// <summary>Integration log: what was sent and the answer, without personal data (hash of the payload only).</summary>
public class HiringSyncLogModel : BaseModel
{
    public int HiringRecordId { get; set; }

    public virtual HiringRecordModel? HiringRecord { get; set; }

    public ErpSyncDirection Direction { get; set; }

    public bool Success { get; set; }

    public int? HttpStatus { get; set; }

    [StringLength(1000)]
    public string? Message { get; set; }

    [StringLength(64)]
    public string? PayloadHash { get; set; }

    public int DurationMs { get; set; }
}

// ------------------------------------------------------------------ onboarding

/// <summary>Task template: filters (null = all) choose the tasks of a new hire.</summary>
public class OnboardingTaskTemplateModel : BaseModel
{
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? NameAr { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    public OnboardingParty Party { get; set; }

    public OnboardingTaskCategory Category { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Normal;

    /// <summary>Due date = joining date + days (negative = before joining).</summary>
    public int DueDaysFromJoining { get; set; }

    public bool IsMandatory { get; set; } = true;

    public int? BranchId { get; set; }

    [StringLength(50)]
    public string? DepartmentCode { get; set; }

    [StringLength(150)]
    public string? JobTitle { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }
}

/// <summary>Responsible employee of a party (IT, Finance...), optionally per branch.</summary>
public class OnboardingPartyAssigneeModel : BaseModel
{
    public OnboardingParty Party { get; set; }

    public int UserId { get; set; }

    /// <summary>Null = every branch.</summary>
    public int? BranchId { get; set; }
}

public class OnboardingPlanModel : BaseModel
{
    public int HiringRecordId { get; set; }

    public virtual HiringRecordModel? HiringRecord { get; set; }

    public int ApplicationId { get; set; }

    public int CandidateId { get; set; }

    [StringLength(150)]
    public string EmployeeName { get; set; } = string.Empty;

    [StringLength(50)]
    public string? EmployeeNumber { get; set; }

    [StringLength(150)]
    public string JobTitle { get; set; } = string.Empty;

    [StringLength(50)]
    public string DepartmentCode { get; set; } = string.Empty;

    public int? BranchId { get; set; }

    public int? ManagerId { get; set; }

    public DateTime JoiningDate { get; set; }

    public DateTime? ActualJoiningDate { get; set; }

    public OnboardingPlanStatus Status { get; set; } = OnboardingPlanStatus.InProgress;

    public DateTime? EmployeeConfirmedAt { get; set; }

    public DateTime? ManagerConfirmedAt { get; set; }

    public int? ManagerConfirmedBy { get; set; }

    public DateTime? HrConfirmedAt { get; set; }

    public int? HrConfirmedBy { get; set; }

    public DateTime? CompletedAt { get; set; }

    public virtual ICollection<OnboardingTaskModel> Tasks { get; set; } = new List<OnboardingTaskModel>();
}

public class OnboardingTaskModel : BaseModel
{
    public int PlanId { get; set; }

    public virtual OnboardingPlanModel? Plan { get; set; }

    public int? TemplateId { get; set; }

    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(200)]
    public string? NameAr { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }

    public OnboardingParty Party { get; set; }

    public OnboardingTaskCategory Category { get; set; }

    public int? AssigneeId { get; set; }

    public DateTime DueDate { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Normal;

    public bool IsMandatory { get; set; } = true;

    public OnboardingTaskStatus Status { get; set; } = OnboardingTaskStatus.NotStarted;

    [StringLength(2000)]
    public string? Comment { get; set; }

    public DateTime? CompletedAt { get; set; }

    public int? CompletedBy { get; set; }

    public DateTime? LastReminderAt { get; set; }

    public DateTime? EscalatedAt { get; set; }

    public int SortOrder { get; set; }
}

// ------------------------------------------------------------------ talent pool

public class CandidateTagModel : BaseModel
{
    public int CandidateId { get; set; }

    public virtual CandidateModel? Candidate { get; set; }

    [StringLength(60)]
    public string Tag { get; set; } = string.Empty;
}

public class CandidateContactLogModel : BaseModel
{
    public int CandidateId { get; set; }

    public virtual CandidateModel? Candidate { get; set; }

    public ContactChannel Channel { get; set; }

    [StringLength(2000)]
    public string Note { get; set; } = string.Empty;

    public DateTime ContactedAt { get; set; }

    /// <summary>Job discussed with the candidate (optional).</summary>
    public int? JobOpeningId { get; set; }
}

// ------------------------------------------------------------------ messages

/// <summary>
/// Bilingual e-mail template of a recruitment event, editable by HR. No row = built-in text;
/// an inactive row = the e-mail is not sent (e.g. no rejection e-mail).
/// </summary>
public class RecruitmentMessageTemplateModel : BaseModel
{
    [StringLength(60)]
    public string EventKey { get; set; } = string.Empty;

    [StringLength(250)]
    public string SubjectEn { get; set; } = string.Empty;

    [StringLength(250)]
    public string SubjectAr { get; set; } = string.Empty;

    public string BodyEn { get; set; } = string.Empty;

    public string BodyAr { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}

// ------------------------------------------------------------------ salary lines (offers and hires)

/// <summary>
/// One salary line of a job offer version or of a hiring record: a salary code (basic salary, housing…) and its
/// monthly amount. Code, name and the basic flag are copied from the salary code so an approved offer never
/// changes when the setup changes. The fixed salary columns of the offer / hire (BasicSalary, HousingAllowance…)
/// are kept as totals of these lines for the letters, reports and the ERP payload.
/// </summary>
public class RecruitmentSalaryLineModel : BaseModel
{
    public int? OfferVersionId { get; set; }

    public virtual JobOfferVersionModel? OfferVersion { get; set; }

    public int? HiringRecordId { get; set; }

    public virtual HiringRecordModel? HiringRecord { get; set; }

    public int SalaryCodeId { get; set; }

    public virtual LoqaHR.Access.Models.EmployeeRecords.SalaryCodeModel? SalaryCode { get; set; }

    [StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public bool IsBasic { get; set; }

    public int SortOrder { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }
}
