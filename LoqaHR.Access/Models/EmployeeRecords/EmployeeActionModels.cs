using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.EmployeeRecords
{
    // ====================================================================== promotion / termination / rehire

    public enum EmployeeActionKind
    {
        Promotion = 0,
        Termination = 1,
        Rehire = 2,
    }

    public enum TerminationReason
    {
        EndOfContract = 0,
        ByEmployer = 1,
        MutualAgreement = 2,
        ProbationNotPassed = 3,
        Resignation = 4,
        Retirement = 5,
        Death = 6,
        Other = 9,
    }

    /// <summary>
    /// A change of an employee's employment, approved through the workflow "EmployeeActions" and applied on its
    /// effective date (right away when that date has come, otherwise by the daily job):
    ///  - Promotion: new job title / department / manager / basic salary;
    ///  - Termination: the user is deactivated, the active contract ends, an open probation ends,
    ///    the exit interview is opened (at approval);
    ///  - Rehire: an inactive user is active again (with the new job data, joining date = effective date).
    /// The previous values are kept (Old*) for the history.
    /// </summary>
    public class EmployeeActionRequestModel : BaseModel
    {
        public int UserId { get; set; }

        public EmployeeActionKind Kind { get; set; }

        public DateTime EffectiveDate { get; set; }

        [MaxLength(500)]
        public string? Reason { get; set; }

        public TerminationReason? TerminationReason { get; set; }

        [MaxLength(100)]
        public string? NewJobTitle { get; set; }

        [MaxLength(50)]
        public string? NewDepartmentCode { get; set; }

        public int? NewManagerId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? NewBasicSalary { get; set; }

        [MaxLength(100)]
        public string? OldJobTitle { get; set; }

        [MaxLength(50)]
        public string? OldDepartmentCode { get; set; }

        public int? OldManagerId { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? OldBasicSalary { get; set; }

        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        public int? ApprovedBy { get; set; }

        public DateTime? ApprovedOn { get; set; }

        /// <summary>When the change was written to the employee.</summary>
        public DateTime? AppliedAt { get; set; }
    }

    // ====================================================================== exit

    public enum ExitSource
    {
        Resignation = 0,
        Termination = 1,
    }

    public enum ExitInterviewStatus
    {
        Pending = 0,
        Completed = 1,
        Skipped = 2,
    }

    public enum ExitReason
    {
        BetterOffer = 0,
        Compensation = 1,
        Management = 2,
        CareerGrowth = 3,
        WorkEnvironment = 4,
        WorkLifeBalance = 5,
        Relocation = 6,
        Personal = 7,
        Retirement = 8,
        Other = 9,
    }

    /// <summary>Exit interview of a leaving employee (opened when a resignation or termination is approved).</summary>
    public class ExitInterviewModel : BaseModel
    {
        public int UserId { get; set; }

        public ExitSource Source { get; set; }

        /// <summary>Resignation request id or employee action id.</summary>
        public int SourceId { get; set; }

        public DateTime LastWorkingDate { get; set; }

        public ExitInterviewStatus Status { get; set; } = ExitInterviewStatus.Pending;

        public ExitReason? MainReason { get; set; }

        /// <summary>1..5</summary>
        public int? RateManagement { get; set; }
        public int? RateEnvironment { get; set; }
        public int? RateCompensation { get; set; }
        public int? RateGrowth { get; set; }

        public bool? WouldRecommend { get; set; }

        public bool? WouldReturn { get; set; }

        [MaxLength(2000)]
        public string? Comments { get; set; }

        public DateTime? SubmittedAt { get; set; }

        public int? SubmittedBy { get; set; }
    }

    public enum HandoverStatus
    {
        Open = 0,
        Done = 1,
        Cancelled = 2,
    }

    /// <summary>Knowledge transfer: something the leaving employee hands over, to whom, by when.</summary>
    public class HandoverTaskModel : BaseModel
    {
        /// <summary>The leaving employee.</summary>
        public int UserId { get; set; }

        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        /// <summary>Who receives it.</summary>
        public int? ReceiverId { get; set; }

        public DateTime? DueDate { get; set; }

        public HandoverStatus Status { get; set; } = HandoverStatus.Open;

        public DateTime? DoneAt { get; set; }

        public int? DoneBy { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }
    }

    // ====================================================================== provisioning

    public enum ProvisioningKind
    {
        Laptop = 0,
        Phone = 1,
        EmailAccount = 2,
        SystemAccess = 3,
        AccessCard = 4,
        Desk = 5,
        Vehicle = 6,
        Other = 9,
    }

    public enum ProvisioningItemStatus
    {
        /// <summary>The request is not approved yet.</summary>
        Waiting = 0,
        Open = 1,
        Done = 2,
        NotPossible = 3,
        Cancelled = 4,
    }

    /// <summary>Assets / accounts / access for an employee (new joiner, transfer, rehire), approved then handled by IT, admin...</summary>
    public class ProvisioningRequestModel : BaseModel
    {
        public int UserId { get; set; }

        public DateTime NeededBy { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        public int? ApprovedBy { get; set; }

        public DateTime? ApprovedOn { get; set; }

        public List<ProvisioningItemModel> Items { get; set; } = new();
    }

    public class ProvisioningItemModel : BaseModel
    {
        public int RequestId { get; set; }

        public ProvisioningKind Kind { get; set; }

        [MaxLength(300)]
        public string? Details { get; set; }

        /// <summary>Who handles it (same parties as onboarding: IT, Administration, Security...).</summary>
        public OnboardingParty Party { get; set; }

        public ProvisioningItemStatus Status { get; set; } = ProvisioningItemStatus.Waiting;

        /// <summary>Asset / account given (serial, e-mail...).</summary>
        [MaxLength(100)]
        public string? Reference { get; set; }

        public int? HandledBy { get; set; }

        public DateTime? HandledAt { get; set; }

        [MaxLength(300)]
        public string? Notes { get; set; }

        [ForeignKey(nameof(RequestId))]
        public ProvisioningRequestModel? Request { get; set; }
    }
}
