using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.Recruitment;

// =====================================================================================
//  Job openings, candidates and applications (ATS).
// =====================================================================================

/// <summary>A vacancy opened from an approved requisition and published to candidates.</summary>
public class JobOpeningModel : BaseModel
{
    /// <summary>Reference shown to candidates (JOB-2026-0001).</summary>
    [StringLength(30)]
    public string ReferenceNumber { get; set; } = string.Empty;

    /// <summary>Approved requisition. Null only with an exception (BR-01).</summary>
    public int? RequisitionId { get; set; }

    public virtual JobRequisitionModel? Requisition { get; set; }

    public bool IsWithoutRequisition { get; set; }

    [StringLength(1000)]
    public string? ExceptionReason { get; set; }

    public JobOpeningStatus Status { get; set; } = JobOpeningStatus.Draft;

    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [StringLength(150)]
    public string? TitleAr { get; set; }

    public int? BranchId { get; set; }

    [StringLength(50)]
    public string DepartmentCode { get; set; } = string.Empty;

    [StringLength(120)]
    public string JobTitle { get; set; } = string.Empty;

    public EmploymentType EmploymentType { get; set; } = EmploymentType.FullTime;

    [StringLength(150)]
    public string? WorkLocation { get; set; }

    public int Vacancies { get; set; } = 1;

    /// <summary>AspNetUsers.Id of the recruiter in charge.</summary>
    public int? RecruiterId { get; set; }

    /// <summary>AspNetUsers.Id of the hiring manager.</summary>
    public int? HiringManagerId { get; set; }

    [StringLength(4000)]
    public string? Description { get; set; }

    [StringLength(4000)]
    public string? DescriptionAr { get; set; }

    [StringLength(4000)]
    public string? Requirements { get; set; }

    public int? MinExperienceYears { get; set; }

    public bool ShowSalary { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? SalaryFrom { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? SalaryTo { get; set; }

    /// <summary>Visible on the careers portal (false = internal / agency only).</summary>
    public bool IsPublic { get; set; } = true;

    public DateTime? PublishDate { get; set; }

    public DateTime? CloseDate { get; set; }

    public DateTime? PublishedAt { get; set; }

    public int HiredCount { get; set; }

    /// <summary>Batch 2: screening template (null = the default template).</summary>
    public int? ScreeningTemplateId { get; set; }

    public virtual ICollection<JobOpeningChannelModel> Channels { get; set; } = new List<JobOpeningChannelModel>();
}

/// <summary>Where the opening was advertised (portal, LinkedIn, job boards, referral...).</summary>
public class JobOpeningChannelModel : BaseModel
{
    public int JobOpeningId { get; set; }

    public virtual JobOpeningModel? JobOpening { get; set; }

    public PostingChannel Channel { get; set; }

    [StringLength(500)]
    public string? Url { get; set; }

    [StringLength(100)]
    public string? CampaignCode { get; set; }

    public DateTime? PostedAt { get; set; }

    public DateTime? EndedAt { get; set; }
}

/// <summary>One person, whatever the number of jobs he applies to (BR-06).</summary>
public class CandidateModel : BaseModel
{
    [StringLength(30)]
    public string CandidateNumber { get; set; } = string.Empty;

    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Lower case. Unique per tenant: it is the login of the careers portal.</summary>
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Mobile { get; set; }

    public DateTime? DateOfBirth { get; set; }

    [StringLength(60)]
    public string? Nationality { get; set; }

    [StringLength(80)]
    public string? City { get; set; }

    [StringLength(80)]
    public string? Country { get; set; }

    [StringLength(120)]
    public string? CurrentJobTitle { get; set; }

    [StringLength(150)]
    public string? CurrentEmployer { get; set; }

    [Column(TypeName = "decimal(5,1)")]
    public decimal? TotalExperienceYears { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? ExpectedSalary { get; set; }

    public int? NoticePeriodDays { get; set; }

    public DateTime? AvailabilityDate { get; set; }

    [StringLength(300)]
    public string? LinkedInUrl { get; set; }

    public CandidateSource Source { get; set; } = CandidateSource.CareersPortal;

    /// <summary>Internal candidate (AspNetUsers.Id) for internal postings.</summary>
    public int? EmployeeUserId { get; set; }

    /// <summary>Privacy consent (required before applying).</summary>
    public DateTime? ConsentAt { get; set; }

    [StringLength(20)]
    public string? ConsentVersion { get; set; }

    public DateTime? EmailVerifiedAt { get; set; }

    public DateTime? LastLoginAt { get; set; }

    /// <summary>Personal data removed on request / retention policy (record kept for history).</summary>
    public bool IsAnonymized { get; set; }

    public virtual ICollection<CandidateEducationModel> Educations { get; set; } = new List<CandidateEducationModel>();

    public virtual ICollection<CandidateExperienceModel> Experiences { get; set; } = new List<CandidateExperienceModel>();

    public virtual ICollection<CandidateSkillModel> Skills { get; set; } = new List<CandidateSkillModel>();

    public virtual ICollection<JobApplicationModel> Applications { get; set; } = new List<JobApplicationModel>();
}

public class CandidateEducationModel : BaseModel
{
    public int CandidateId { get; set; }

    public virtual CandidateModel? Candidate { get; set; }

    [StringLength(100)]
    public string Degree { get; set; } = string.Empty;

    [StringLength(150)]
    public string? University { get; set; }

    [StringLength(120)]
    public string? Major { get; set; }

    public int? GraduationYear { get; set; }

    [StringLength(20)]
    public string? Gpa { get; set; }
}

public class CandidateExperienceModel : BaseModel
{
    public int CandidateId { get; set; }

    public virtual CandidateModel? Candidate { get; set; }

    [StringLength(150)]
    public string Company { get; set; } = string.Empty;

    [StringLength(120)]
    public string Position { get; set; } = string.Empty;

    public DateTime? FromDate { get; set; }

    /// <summary>Null = current job.</summary>
    public DateTime? ToDate { get; set; }

    [StringLength(2000)]
    public string? Responsibilities { get; set; }

    [StringLength(300)]
    public string? ReasonForLeaving { get; set; }
}

/// <summary>Skill, language, certification or professional license.</summary>
public class CandidateSkillModel : BaseModel
{
    public int CandidateId { get; set; }

    public virtual CandidateModel? Candidate { get; set; }

    public CandidateSkillKind Kind { get; set; } = CandidateSkillKind.Skill;

    [StringLength(120)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Level (e.g. Beginner / Fluent) or license number.</summary>
    [StringLength(60)]
    public string? Level { get; set; }

    [StringLength(150)]
    public string? Issuer { get; set; }

    public DateTime? ExpiresOn { get; set; }
}

/// <summary>Application of one candidate to one job opening (unique pair, BR-05).</summary>
public class JobApplicationModel : BaseModel
{
    [StringLength(30)]
    public string ApplicationNumber { get; set; } = string.Empty;

    public int CandidateId { get; set; }

    public virtual CandidateModel? Candidate { get; set; }

    public int JobOpeningId { get; set; }

    public virtual JobOpeningModel? JobOpening { get; set; }

    public ApplicationStage Stage { get; set; } = ApplicationStage.New;

    /// <summary>Stage before OnHold (to resume).</summary>
    public ApplicationStage? PreviousStage { get; set; }

    public DateTime StageChangedAt { get; set; }

    public DateTime AppliedAt { get; set; }

    public CandidateSource Source { get; set; } = CandidateSource.CareersPortal;

    [StringLength(100)]
    public string? CampaignCode { get; set; }

    /// <summary>Employee who referred the candidate (AspNetUsers.Id).</summary>
    public int? ReferredByUserId { get; set; }

    [StringLength(3000)]
    public string? CoverLetter { get; set; }

    /// <summary>Expected salary when applying (the profile value can change later).</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal? ExpectedSalary { get; set; }

    [StringLength(1000)]
    public string? LastStageReason { get; set; }

    public DateTime? WithdrawnAt { get; set; }

    public virtual ICollection<JobApplicationNoteModel> Notes { get; set; } = new List<JobApplicationNoteModel>();
}

/// <summary>Internal note: never shown to the candidate.</summary>
public class JobApplicationNoteModel : BaseModel
{
    public int ApplicationId { get; set; }

    public virtual JobApplicationModel? Application { get; set; }

    public ApplicationNoteVisibility Visibility { get; set; } = ApplicationNoteVisibility.RecruitmentTeam;

    [StringLength(3000)]
    public string Text { get; set; } = string.Empty;
}

// =====================================================================================
//  Shared tables of the module
// =====================================================================================

/// <summary>
/// Uploaded file (CV, certificate, job description...). Stored OUTSIDE wwwroot and only served
/// through authorised download endpoints (no public URL).
/// </summary>
public class RecruitmentFileModel : BaseModel
{
    public RecruitmentEntity Entity { get; set; }

    public int EntityId { get; set; }

    public RecruitmentFileCategory Category { get; set; }

    [StringLength(255)]
    public string FileName { get; set; } = string.Empty;

    /// <summary>Path relative to the recruitment files folder.</summary>
    [StringLength(300)]
    public string StoredPath { get; set; } = string.Empty;

    [StringLength(100)]
    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public int? UploadedByCandidateId { get; set; }

    public bool IsDeleted { get; set; }
}

/// <summary>
/// Audit / history of every recruitment record (requisition, opening, application...):
/// action, previous and new status, who, when, reason. Never deleted (BR-15).
/// </summary>
public class RecruitmentAuditModel : BaseModel
{
    public RecruitmentEntity Entity { get; set; }

    public int EntityId { get; set; }

    [StringLength(50)]
    public string Action { get; set; } = string.Empty;

    [StringLength(40)]
    public string? FromStatus { get; set; }

    [StringLength(40)]
    public string? ToStatus { get; set; }

    [StringLength(1000)]
    public string? Reason { get; set; }

    /// <summary>Candidate who did the action (portal). CreatedBy = internal user.</summary>
    public int? CandidateId { get; set; }

    /// <summary>Changed values (JSON, no sensitive data).</summary>
    [StringLength(4000)]
    public string? Details { get; set; }
}

/// <summary>Running numbers per tenant / prefix / year (REQ-2026-0001...).</summary>
public class RecruitmentSequenceModel : BaseModel
{
    [StringLength(10)]
    public string Prefix { get; set; } = string.Empty;

    public int Year { get; set; }

    public int LastValue { get; set; }
}

/// <summary>One-time code for the careers portal login (no password is stored).</summary>
public class CandidateLoginCodeModel : BaseModel
{
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>SHA-256 of the code + email (the code itself is never stored).</summary>
    [StringLength(100)]
    public string CodeHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public int Attempts { get; set; }

    public DateTime? UsedAt { get; set; }
}
