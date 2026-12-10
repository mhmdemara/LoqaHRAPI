using System;
using System.Collections.Generic;
using LoqaHR.Access.Models.EmployeeRelations;
using LoqaHR.Dtos.Performance;

namespace LoqaHR.Dtos.EmployeeRelations
{
    // ====================================================================== violations list

    public class PenaltyStepDto
    {
        public int Occurrence { get; set; }
        public PenaltyType PenaltyType { get; set; }
        public decimal Value { get; set; }
    }

    public class ViolationDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public ViolationCategory Category { get; set; }
        public bool IsActive { get; set; }
        public int SortOrder { get; set; }
        public List<PenaltyStepDto> Steps { get; set; } = new();
        public int CasesCount { get; set; }
    }

    public class SaveViolationDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public ViolationCategory Category { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
        public List<PenaltyStepDto> Steps { get; set; } = new();
    }

    // ====================================================================== letter templates

    public class LetterTemplateDto
    {
        public int Id { get; set; }
        public ErLetterType Type { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public bool RequiresSignature { get; set; }
        public bool IsActive { get; set; }
    }

    // ====================================================================== cases

    public class ErFileDto
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public DateTime UploadedAt { get; set; }
    }

    public class ErSessionDto
    {
        public int Id { get; set; }
        public DateTime SessionAt { get; set; }
        public string? Location { get; set; }
        public string? Attendees { get; set; }
        public string? Minutes { get; set; }
        public bool EmployeeAttended { get; set; }
    }

    public class ErCaseDto
    {
        public int Id { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public PerfPersonDto Employee { get; set; } = new();
        public int? ViolationId { get; set; }
        public string? ViolationCode { get; set; }
        public string? ViolationName { get; set; }
        public DateTime IncidentDate { get; set; }
        public ErCaseSource Source { get; set; }
        public string? ReportedByName { get; set; }
        public DateTime ReportedAt { get; set; }
        public string Description { get; set; } = string.Empty;
        public ErCaseStatus Status { get; set; }
        public int? InvestigatorId { get; set; }
        public string? InvestigatorName { get; set; }
        public DateTime? InvestigationStartedAt { get; set; }
        public string? EmployeeStatement { get; set; }
        public DateTime? StatementAt { get; set; }
        public ErOutcome? Outcome { get; set; }
        public string? DecisionNote { get; set; }
        public DateTime? DecidedAt { get; set; }
        public int? ComplaintId { get; set; }
        public List<ErSessionDto> Sessions { get; set; } = new();
        public List<ErFileDto> Files { get; set; } = new();
        public List<ErLetterDto> Letters { get; set; } = new();
        public ErPenaltyDto? Penalty { get; set; }

        /// <summary>Days since the incident (the law: no penalty for a violation known more than 30 days ago).</summary>
        public int DaysSinceIncident { get; set; }

        /// <summary>HR / investigator: full case. Reporter: summary only.</summary>
        public bool CanManage { get; set; }
        public bool CanDecide { get; set; }
    }

    public class ReportCaseDto
    {
        public int UserId { get; set; }
        public int? ViolationId { get; set; }
        public string? IncidentDate { get; set; }
        public string Description { get; set; } = string.Empty;
    }

    public class StartInvestigationDto
    {
        public int CaseId { get; set; }
        public int? InvestigatorId { get; set; }
        public int? ViolationId { get; set; }
    }

    public class SaveSessionDto
    {
        public int Id { get; set; }
        public int CaseId { get; set; }
        public string? SessionAt { get; set; }
        public string? Location { get; set; }
        public string? Attendees { get; set; }
        public string? Minutes { get; set; }
        public bool EmployeeAttended { get; set; }

        /// <summary>New session: issue the "investigation summons" letter to the employee.</summary>
        public bool IssueSummons { get; set; }
    }

    public class StatementDto
    {
        public int CaseId { get; set; }
        public string Statement { get; set; } = string.Empty;
    }

    /// <summary>What the list says for the employee's next occurrence of the violation.</summary>
    public class PenaltySuggestionDto
    {
        public int Occurrence { get; set; }
        public PenaltyType? PenaltyType { get; set; }
        public decimal? Value { get; set; }
        public decimal DailyWage { get; set; }
        public decimal DeductionAmount { get; set; }
        public List<ErPenaltyDto> Previous { get; set; } = new();

        /// <summary>Deductions already in the same month, in days of wage.</summary>
        public decimal MonthDeductionDays { get; set; }
        public int MaxMonthlyDeductionDays { get; set; }
    }

    public class DecideCaseDto
    {
        public int CaseId { get; set; }
        public ErOutcome Outcome { get; set; }
        public int? ViolationId { get; set; }
        public PenaltyType? PenaltyType { get; set; }
        public decimal? Value { get; set; }
        public string? EffectiveDate { get; set; }
        public string? Note { get; set; }

        /// <summary>Issue the "penalty notice" letter from its template.</summary>
        public bool IssueLetter { get; set; } = true;
    }

    public class DismissCaseDto
    {
        public int CaseId { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    // ====================================================================== penalties and appeals

    public class ErAppealDto
    {
        public int Id { get; set; }
        public int PenaltyId { get; set; }
        public string PenaltyNumber { get; set; } = string.Empty;
        public PerfPersonDto Employee { get; set; } = new();
        public string Reason { get; set; } = string.Empty;
        public AppealStatus Status { get; set; }
        public DateTime SubmittedAt { get; set; }
        public string? DecisionNote { get; set; }
        public DateTime? DecidedAt { get; set; }
        public PenaltyType? OldPenaltyType { get; set; }
        public decimal? OldValue { get; set; }
        public PenaltyType PenaltyType { get; set; }
        public decimal Value { get; set; }
        public string? ViolationName { get; set; }
    }

    public class ErPenaltyDto
    {
        public int Id { get; set; }
        public string PenaltyNumber { get; set; } = string.Empty;
        public int CaseId { get; set; }
        public string CaseNumber { get; set; } = string.Empty;
        public PerfPersonDto Employee { get; set; } = new();
        public string? ViolationName { get; set; }
        public int Occurrence { get; set; }
        public PenaltyType PenaltyType { get; set; }
        public decimal Value { get; set; }
        public decimal DailyWage { get; set; }
        public decimal DeductionAmount { get; set; }
        public DateTime EffectiveDate { get; set; }
        public DateTime ExpiresOn { get; set; }
        public PenaltyStatus Status { get; set; }
        public bool IsExpired { get; set; }
        public PayrollStatus PayrollStatus { get; set; }
        public string? PayrollPeriod { get; set; }
        public DateTime? PayrollSentAt { get; set; }
        public string? CancelReason { get; set; }
        public DateTime AppealDeadline { get; set; }
        public bool CanAppeal { get; set; }
        public ErAppealDto? Appeal { get; set; }
    }

    public class CancelPenaltyDto
    {
        public int PenaltyId { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class SubmitAppealDto
    {
        public int PenaltyId { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public class DecideAppealDto
    {
        public int AppealId { get; set; }
        public AppealStatus Decision { get; set; }
        public PenaltyType? PenaltyType { get; set; }
        public decimal? Value { get; set; }
        public string? Note { get; set; }
    }

    public class MarkPayrollDto
    {
        public List<int> PenaltyIds { get; set; } = new();
    }

    // ====================================================================== complaints

    public class ErComplaintDto
    {
        public int Id { get; set; }
        public string ComplaintNumber { get; set; } = string.Empty;

        /// <summary>Hidden (null) to HR when anonymous.</summary>
        public PerfPersonDto? Employee { get; set; }
        public bool IsAnonymous { get; set; }
        public ComplaintCategory Category { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public int? AgainstUserId { get; set; }
        public string? AgainstName { get; set; }
        public ComplaintStatus Status { get; set; }
        public int? AssignedTo { get; set; }
        public string? AssignedName { get; set; }
        public string? Response { get; set; }
        public DateTime SubmittedAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public int? CaseId { get; set; }
        public string? CaseNumber { get; set; }
        public bool IsMine { get; set; }
    }

    public class SubmitComplaintDto
    {
        public ComplaintCategory Category { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public int? AgainstUserId { get; set; }
        public bool IsAnonymous { get; set; }
    }

    public class HandleComplaintDto
    {
        public int Id { get; set; }
        public ComplaintStatus Status { get; set; }
        public int? AssignedTo { get; set; }
        public string? Response { get; set; }
    }

    public class EscalateComplaintDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int? ViolationId { get; set; }
    }

    // ====================================================================== policies

    public class ErPolicyDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Category { get; set; }
        public string Content { get; set; } = string.Empty;
        public int? FileId { get; set; }
        public string? FileName { get; set; }
        public int Version { get; set; }
        public PolicyStatus Status { get; set; }
        public DateTime? PublishedAt { get; set; }
        public bool RequiresAcknowledgement { get; set; }
        public bool RequiresSignature { get; set; }
        public List<string> DepartmentCodes { get; set; } = new();
        public int DueDays { get; set; }
        public DateTime? DueDate { get; set; }
        public int Targeted { get; set; }
        public int Acknowledged { get; set; }

        /// <summary>Employee view.</summary>
        public DateTime? MyAcknowledgedAt { get; set; }
        public bool IsOverdue { get; set; }
    }

    public class SavePolicyDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Category { get; set; }
        public string Content { get; set; } = string.Empty;
        public bool RequiresAcknowledgement { get; set; } = true;
        public bool RequiresSignature { get; set; }
        public List<string> DepartmentCodes { get; set; } = new();
        public int DueDays { get; set; } = 7;
    }

    public class PolicyAckRowDto
    {
        public PerfPersonDto Employee { get; set; } = new();
        public DateTime? AcknowledgedAt { get; set; }
        public bool Signed { get; set; }
        public DateTime? RemindedAt { get; set; }
    }

    // ====================================================================== letters and signature

    public class ErLetterDto
    {
        public int Id { get; set; }
        public string LetterNumber { get; set; } = string.Empty;
        public ErLetterType Type { get; set; }
        public PerfPersonDto Employee { get; set; } = new();
        public int? CaseId { get; set; }
        public string? CaseNumber { get; set; }
        public int? PenaltyId { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string? IssuedByName { get; set; }
        public DateTime IssuedAt { get; set; }
        public bool RequiresSignature { get; set; }
        public DateTime? ReadAt { get; set; }
        public DateTime? SignedAt { get; set; }
        public DateTime? RefusedAt { get; set; }
        public string? RefusalNote { get; set; }
        public ErSignatureDto? Signature { get; set; }
    }

    public class ErSignatureDto
    {
        public DateTime SignedAt { get; set; }
        public string DocumentHash { get; set; } = string.Empty;
        public string? IpAddress { get; set; }
        public string Channel { get; set; } = string.Empty;
        /// <summary>The text still matches the signed hash.</summary>
        public bool IsValid { get; set; }
    }

    public class IssueLetterDto
    {
        public int UserId { get; set; }
        public int? TemplateId { get; set; }
        public ErLetterType Type { get; set; }
        public int? CaseId { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public bool RequiresSignature { get; set; } = true;
    }

    /// <summary>Template filled for an employee (preview before issuing).</summary>
    public class RenderLetterDto
    {
        public int TemplateId { get; set; }
        public int UserId { get; set; }
        public int? CaseId { get; set; }
    }

    public class RefusalDto
    {
        public int LetterId { get; set; }
        public string Note { get; set; } = string.Empty;
    }

    public class SignRequestDto
    {
        public SignedDocumentType DocumentType { get; set; }
        public int DocumentId { get; set; }
    }

    public class SignConfirmDto
    {
        public SignedDocumentType DocumentType { get; set; }
        public int DocumentId { get; set; }
        public string Code { get; set; } = string.Empty;
    }

    public class SignCodeSentDto
    {
        public string Channel { get; set; } = string.Empty;
        /// <summary>Masked e-mail the code was sent to.</summary>
        public string? SentTo { get; set; }
        public DateTime ExpiresAt { get; set; }
    }

    // ====================================================================== employee and dashboard

    public class MyRelationsDto
    {
        public List<ErPenaltyDto> Penalties { get; set; } = new();
        public List<ErLetterDto> Letters { get; set; } = new();
        public List<ErCaseDto> Summons { get; set; } = new();
        public List<ErComplaintDto> Complaints { get; set; } = new();
        public List<ErPolicyDto> Policies { get; set; } = new();
        public int AppealDays { get; set; }
    }

    public class ErSummaryDto
    {
        public int OpenCases { get; set; }
        public int Reported { get; set; }
        public int UnderInvestigation { get; set; }
        public int OldCases { get; set; }
        public int ActivePenalties { get; set; }
        public int OpenAppeals { get; set; }
        public int OpenComplaints { get; set; }
        public int PayrollPending { get; set; }
        public decimal PayrollPendingAmount { get; set; }
        public int LettersToSign { get; set; }
        public int PoliciesPendingAcks { get; set; }
        public List<CountDto> ByViolation { get; set; } = new();
    }

    public class CountDto
    {
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
