using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.EmployeeRelations
{
    // =====================================================================================
    //  Phase 2 / module 4: employee relations — the company's violations and penalties list
    //  (default from the Saudi model work regulation, edited by HR), disciplinary cases with
    //  investigation, penalties (validity, deduction to payroll), appeals, complaints, policy
    //  acknowledgement and official letters signed with an internal OTP e-signature.
    // =====================================================================================

    public enum ViolationCategory
    {
        WorkHours = 0,
        WorkOrganization = 1,
        Conduct = 2,
        Other = 3,
    }

    /// <summary>Penalties of the Saudi labor law (art. 66) as used by the model work regulation.</summary>
    public enum PenaltyType
    {
        /// <summary>Written warning (إنذار كتابي).</summary>
        Warning = 0,
        /// <summary>Deduction of a percentage of one day's wage (Value = %).</summary>
        WagePercent = 1,
        /// <summary>Deduction of days of wage (Value = days).</summary>
        WageDays = 2,
        /// <summary>Suspension from work without pay (Value = days).</summary>
        Suspension = 3,
        /// <summary>Denial of the next increment or promotion.</summary>
        DenyPromotion = 4,
        /// <summary>Dismissal with the end-of-service award.</summary>
        DismissalWithAward = 5,
        /// <summary>Dismissal without award (art. 80).</summary>
        DismissalWithoutAward = 6,
    }

    /// <summary>A violation of the company's list with its penalty for each recurrence.</summary>
    public class ViolationModel : BaseModel
    {
        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(400)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        public ViolationCategory Category { get; set; }

        public bool IsActive { get; set; } = true;

        public int SortOrder { get; set; }

        public List<ViolationPenaltyStepModel> Steps { get; set; } = new();
    }

    /// <summary>Penalty of the n-th occurrence (1 = first time) within the recurrence period.</summary>
    public class ViolationPenaltyStepModel : BaseModel
    {
        public int ViolationId { get; set; }
        public ViolationModel? Violation { get; set; }

        public int Occurrence { get; set; }

        public PenaltyType PenaltyType { get; set; }

        /// <summary>% of a day's wage or number of days, by type.</summary>
        [Column(TypeName = "decimal(6,2)")]
        public decimal Value { get; set; }
    }

    public enum ErCaseSource
    {
        Manager = 0,
        Hr = 1,
        Complaint = 2,
        Attendance = 3,
    }

    public enum ErCaseStatus
    {
        /// <summary>Reported, waiting for HR.</summary>
        Reported = 0,
        UnderInvestigation = 1,
        /// <summary>Decided: penalty issued or no violation.</summary>
        Decided = 2,
        /// <summary>Filed without investigation (not founded, duplicate…).</summary>
        Dismissed = 3,
    }

    public enum ErOutcome
    {
        NoViolation = 0,
        Penalty = 1,
    }

    /// <summary>A disciplinary case about one employee: report, investigation sessions, decision.</summary>
    public class ErCaseModel : BaseModel
    {
        [Required, MaxLength(30)]
        public string CaseNumber { get; set; } = string.Empty;

        public int UserId { get; set; }
        public AppUser? User { get; set; }

        public int? ViolationId { get; set; }
        public ViolationModel? Violation { get; set; }

        public DateTime IncidentDate { get; set; }

        public ErCaseSource Source { get; set; }

        /// <summary>Who reported it (manager / HR).</summary>
        public int ReportedBy { get; set; }

        [Required, MaxLength(3000)]
        public string Description { get; set; } = string.Empty;

        public ErCaseStatus Status { get; set; } = ErCaseStatus.Reported;

        /// <summary>Who investigates (HR or a member named by HR). Sees the case.</summary>
        public int? InvestigatorId { get; set; }

        public DateTime? InvestigationStartedAt { get; set; }

        /// <summary>The employee's written statement (answer to the summons).</summary>
        [MaxLength(4000)]
        public string? EmployeeStatement { get; set; }

        public DateTime? StatementAt { get; set; }

        public ErOutcome? Outcome { get; set; }

        [MaxLength(3000)]
        public string? DecisionNote { get; set; }

        public int? DecidedBy { get; set; }
        public DateTime? DecidedAt { get; set; }

        /// <summary>Complaint this case came from.</summary>
        public int? ComplaintId { get; set; }

        public List<ErSessionModel> Sessions { get; set; } = new();
    }

    /// <summary>An investigation session with its minutes.</summary>
    public class ErSessionModel : BaseModel
    {
        public int CaseId { get; set; }
        public ErCaseModel? Case { get; set; }

        public DateTime SessionAt { get; set; }

        [MaxLength(200)]
        public string? Location { get; set; }

        [MaxLength(500)]
        public string? Attendees { get; set; }

        /// <summary>Minutes: questions and answers.</summary>
        [MaxLength(8000)]
        public string? Minutes { get; set; }

        public bool EmployeeAttended { get; set; }
    }

    public enum PenaltyStatus
    {
        Active = 0,
        UnderAppeal = 1,
        /// <summary>Cancelled by HR or on appeal.</summary>
        Cancelled = 2,
    }

    public enum PayrollStatus
    {
        /// <summary>No money (warning, denial of promotion, dismissal).</summary>
        NotApplicable = 0,
        /// <summary>To be sent to payroll (after the appeal period).</summary>
        Pending = 1,
        Sent = 2,
    }

    /// <summary>A penalty issued from a case decision. It counts for recurrence until it expires.</summary>
    public class ErPenaltyModel : BaseModel
    {
        [Required, MaxLength(30)]
        public string PenaltyNumber { get; set; } = string.Empty;

        public int CaseId { get; set; }
        public ErCaseModel? Case { get; set; }

        public int UserId { get; set; }
        public AppUser? User { get; set; }

        public int? ViolationId { get; set; }
        public ViolationModel? Violation { get; set; }

        /// <summary>1 = first occurrence within the recurrence period.</summary>
        public int Occurrence { get; set; }

        public PenaltyType PenaltyType { get; set; }

        [Column(TypeName = "decimal(6,2)")]
        public decimal Value { get; set; }

        /// <summary>Daily wage used (basic salary / 30) when it was issued.</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal DailyWage { get; set; }

        /// <summary>Money deducted (wage % / days / suspension days × daily wage).</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal DeductionAmount { get; set; }

        public DateTime EffectiveDate { get; set; }

        /// <summary>After this date the penalty no longer counts for recurrence and leaves the active record.</summary>
        public DateTime ExpiresOn { get; set; }

        public PenaltyStatus Status { get; set; } = PenaltyStatus.Active;

        public PayrollStatus PayrollStatus { get; set; }

        /// <summary>Payroll period (yyyy-MM) the deduction goes in.</summary>
        [MaxLength(7)]
        public string? PayrollPeriod { get; set; }

        public DateTime? PayrollSentAt { get; set; }

        [MaxLength(1000)]
        public string? CancelReason { get; set; }

        public int IssuedBy { get; set; }
    }

    public enum AppealStatus
    {
        Submitted = 0,
        /// <summary>The penalty stands.</summary>
        Upheld = 1,
        /// <summary>The penalty was reduced.</summary>
        Modified = 2,
        /// <summary>The penalty was cancelled.</summary>
        Accepted = 3,
        Withdrawn = 4,
    }

    /// <summary>The employee's appeal (تظلم) against a penalty.</summary>
    public class ErAppealModel : BaseModel
    {
        public int PenaltyId { get; set; }
        public ErPenaltyModel? Penalty { get; set; }

        public int UserId { get; set; }

        [Required, MaxLength(3000)]
        public string Reason { get; set; } = string.Empty;

        public AppealStatus Status { get; set; } = AppealStatus.Submitted;

        [MaxLength(3000)]
        public string? DecisionNote { get; set; }

        public int? DecidedBy { get; set; }
        public DateTime? DecidedAt { get; set; }

        /// <summary>Penalty before a "modified" decision (history).</summary>
        public PenaltyType? OldPenaltyType { get; set; }

        [Column(TypeName = "decimal(6,2)")]
        public decimal? OldValue { get; set; }
    }

    public enum ComplaintCategory
    {
        Manager = 0,
        Colleague = 1,
        Harassment = 2,
        Discrimination = 3,
        Workload = 4,
        Pay = 5,
        Safety = 6,
        Other = 7,
    }

    public enum ComplaintStatus
    {
        Submitted = 0,
        InReview = 1,
        Resolved = 2,
        Rejected = 3,
        /// <summary>Became a disciplinary case.</summary>
        Escalated = 4,
        Withdrawn = 5,
    }

    /// <summary>A complaint by an employee. Anonymous ones never show who sent them to HR.</summary>
    public class ErComplaintModel : BaseModel
    {
        [Required, MaxLength(30)]
        public string ComplaintNumber { get; set; } = string.Empty;

        /// <summary>The sender (kept for his own follow-up even when anonymous).</summary>
        public int UserId { get; set; }

        public bool IsAnonymous { get; set; }

        public ComplaintCategory Category { get; set; }

        [Required, MaxLength(200)]
        public string Subject { get; set; } = string.Empty;

        [Required, MaxLength(4000)]
        public string Details { get; set; } = string.Empty;

        /// <summary>The employee the complaint is about (optional).</summary>
        public int? AgainstUserId { get; set; }

        public ComplaintStatus Status { get; set; } = ComplaintStatus.Submitted;

        /// <summary>HR member following it.</summary>
        public int? AssignedTo { get; set; }

        /// <summary>HR's answer, shown to the sender.</summary>
        [MaxLength(3000)]
        public string? Response { get; set; }

        public DateTime? ClosedAt { get; set; }

        public int? CaseId { get; set; }
    }

    public enum PolicyStatus
    {
        Draft = 0,
        Published = 1,
        Archived = 2,
    }

    /// <summary>A company policy employees must read and acknowledge (per version).</summary>
    public class ErPolicyModel : BaseModel
    {
        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? Category { get; set; }

        /// <summary>Text shown to the employee (and hashed for the acknowledgement).</summary>
        [Required]
        public string Content { get; set; } = string.Empty;

        /// <summary>Optional attached file (PDF of the policy).</summary>
        public int? FileId { get; set; }

        /// <summary>Increases at each publication; acknowledgements are per version.</summary>
        public int Version { get; set; }

        public PolicyStatus Status { get; set; } = PolicyStatus.Draft;

        public DateTime? PublishedAt { get; set; }

        public bool RequiresAcknowledgement { get; set; } = true;

        /// <summary>Sign the acknowledgement with an OTP (else a simple confirmation).</summary>
        public bool RequiresSignature { get; set; }

        /// <summary>Comma-separated department codes; empty = every employee.</summary>
        [MaxLength(1000)]
        public string? DepartmentCodes { get; set; }

        /// <summary>Days after publication to acknowledge.</summary>
        public int DueDays { get; set; } = 7;
    }

    public class ErPolicyAckModel : BaseModel
    {
        public int PolicyId { get; set; }
        public ErPolicyModel? Policy { get; set; }

        public int Version { get; set; }

        public int UserId { get; set; }

        public DateTime AcknowledgedAt { get; set; }

        public int? SignatureId { get; set; }
    }

    /// <summary>Last reminder per employee and policy version that is not acknowledged yet.</summary>
    public class ErPolicyReminderModel : BaseModel
    {
        public int PolicyId { get; set; }
        public int Version { get; set; }
        public int UserId { get; set; }
        public DateTime RemindedAt { get; set; }
    }

    public enum ErLetterType
    {
        /// <summary>لفت نظر</summary>
        AttentionNotice = 0,
        /// <summary>استدعاء للتحقيق</summary>
        InvestigationSummons = 1,
        /// <summary>إشعار بقرار جزاء</summary>
        PenaltyNotice = 2,
        /// <summary>إنذار</summary>
        Warning = 3,
        General = 4,
    }

    /// <summary>Template of an official letter; {{Placeholders}} are filled when issuing.</summary>
    public class ErLetterTemplateModel : BaseModel
    {
        public ErLetterType Type { get; set; }

        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required, MaxLength(300)]
        public string Subject { get; set; } = string.Empty;

        [Required, MaxLength(8000)]
        public string Body { get; set; } = string.Empty;

        public bool RequiresSignature { get; set; } = true;

        public bool IsActive { get; set; } = true;
    }

    /// <summary>An issued letter to an employee. Its text is frozen when issued.</summary>
    public class ErLetterModel : BaseModel
    {
        [Required, MaxLength(30)]
        public string LetterNumber { get; set; } = string.Empty;

        public ErLetterType Type { get; set; }

        public int UserId { get; set; }

        public int? CaseId { get; set; }
        public int? PenaltyId { get; set; }

        [Required, MaxLength(300)]
        public string Subject { get; set; } = string.Empty;

        [Required, MaxLength(10000)]
        public string Body { get; set; } = string.Empty;

        public int IssuedBy { get; set; }
        public DateTime IssuedAt { get; set; }

        public bool RequiresSignature { get; set; }

        public DateTime? ReadAt { get; set; }

        public DateTime? SignedAt { get; set; }
        public int? SignatureId { get; set; }

        /// <summary>The employee refused to sign (recorded by HR with the witnesses).</summary>
        public DateTime? RefusedAt { get; set; }

        [MaxLength(1000)]
        public string? RefusalNote { get; set; }
    }

    public enum SignedDocumentType
    {
        Letter = 0,
        Policy = 1,
    }

    /// <summary>An internal e-signature: who signed which document (hash of its text), when, from where.</summary>
    public class ErSignatureModel : BaseModel
    {
        public SignedDocumentType DocumentType { get; set; }
        public int DocumentId { get; set; }

        /// <summary>Policy version (policies only).</summary>
        public int? Version { get; set; }

        public int UserId { get; set; }

        /// <summary>SHA-256 (hex) of the signed text.</summary>
        [Required, MaxLength(64)]
        public string DocumentHash { get; set; } = string.Empty;

        public DateTime SignedAt { get; set; }

        [MaxLength(64)]
        public string? IpAddress { get; set; }

        [MaxLength(300)]
        public string? UserAgent { get; set; }

        /// <summary>How the OTP was delivered: Email / Push.</summary>
        [MaxLength(20)]
        public string Channel { get; set; } = string.Empty;
    }

    /// <summary>One-time code to sign a document (hashed, 10 minutes, 5 attempts).</summary>
    public class ErSignCodeModel : BaseModel
    {
        public SignedDocumentType DocumentType { get; set; }
        public int DocumentId { get; set; }
        public int UserId { get; set; }

        [Required, MaxLength(64)]
        public string CodeHash { get; set; } = string.Empty;

        public DateTime ExpiresAt { get; set; }
        public int Attempts { get; set; }
        public DateTime? UsedAt { get; set; }
    }
}
