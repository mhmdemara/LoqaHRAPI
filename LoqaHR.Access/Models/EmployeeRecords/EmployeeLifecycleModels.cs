using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.EmployeeRecords
{
    // ====================================================================== documents

    /// <summary>Kind of employee document (Iqama, passport, driving licence, medical insurance...). HR setup.</summary>
    public class EmployeeDocumentTypeModel : BaseModel
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public bool RequiresExpiry { get; set; }

        /// <summary>Alert this many days before the expiry date.</summary>
        public int AlertDaysBefore { get; set; } = 30;

        /// <summary>Every active employee should have one (shown in the "missing" list).</summary>
        public bool IsMandatory { get; set; }

        /// <summary>Professional license / certification (shown in learning &amp; development, e.g. SCFHS, SOCPA).</summary>
        public bool IsProfessionalLicense { get; set; }

        public bool IsActive { get; set; } = true;
    }

    /// <summary>A document of an employee, with its number, dates and scanned file.</summary>
    public class EmployeeDocumentModel : BaseModel
    {
        public int UserId { get; set; }

        public int DocumentTypeId { get; set; }

        [MaxLength(50)]
        public string? Number { get; set; }

        public DateTime? IssueDate { get; set; }

        public DateTime? ExpiryDate { get; set; }

        [MaxLength(100)]
        public string? IssuePlace { get; set; }

        [MaxLength(300)]
        public string? Notes { get; set; }

        /// <summary>RecruitmentFiles row (the shared secure file store).</summary>
        public int? FileId { get; set; }

        /// <summary>The expiry date the "expiring soon" alert was sent for (a new date alerts again).</summary>
        public DateTime? ExpiryAlertSentFor { get; set; }

        public bool ExpiredAlertSent { get; set; }

        [ForeignKey(nameof(DocumentTypeId))]
        public EmployeeDocumentTypeModel? DocumentType { get; set; }
    }

    // ====================================================================== contracts

    public enum ContractKind
    {
        /// <summary>غير محدد المدة</summary>
        Unlimited = 0,
        /// <summary>محدد المدة</summary>
        Limited = 1,
    }

    public enum ContractStatus
    {
        Active = 0,
        Renewed = 1,
        Ended = 2,
    }

    public class EmployeeContractModel : BaseModel
    {
        public int UserId { get; set; }

        [Required, MaxLength(50)]
        public string ContractNumber { get; set; } = string.Empty;

        public ContractKind Kind { get; set; }

        public DateTime StartDate { get; set; }

        /// <summary>Required for a limited contract; for an ended one, the last day.</summary>
        public DateTime? EndDate { get; set; }

        public int ProbationDays { get; set; }

        [MaxLength(100)]
        public string? JobTitle { get; set; }

        /// <summary>
        /// Annual leave type of the contract (same list as the employee's LeaveTypeId). Saving the contract in
        /// force today sets it on the employee too.
        /// </summary>
        public int? LeaveTypeId { get; set; }

        [ForeignKey(nameof(LeaveTypeId))]
        public LoqaHR.Access.Models.RequestsType.LeaveTypeModel? LeaveType { get; set; }

        /// <summary>Salary details: one line per salary code (basic, housing, transport…).</summary>
        public List<EmployeeContractSalaryLineModel> SalaryLines { get; set; } = new();

        // Legacy salary columns (before salary codes). Moved to SalaryLines at start-up by
        // ContractSalaryLinesMigrator and then emptied; not used anywhere else. Drop them in a later release.
        [Column(TypeName = "decimal(18,2)")]
        public decimal? BasicSalary { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? HousingAllowance { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? TransportAllowance { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? OtherAllowances { get; set; }

        public ContractStatus Status { get; set; } = ContractStatus.Active;

        /// <summary>The contract this one renewed.</summary>
        public int? RenewedFromId { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public int? FileId { get; set; }

        /// <summary>The end date the "ending soon" alert was sent for.</summary>
        public DateTime? EndAlertSentFor { get; set; }
    }

    /// <summary>
    /// Salary code (HR setup): basic salary and each allowance (housing, transport…). Contracts list their salary
    /// as lines of these codes. Exactly one code of the company is the basic salary (<see cref="IsBasic"/>):
    /// deductions that apply to the basic salary only use it.
    /// </summary>
    public class SalaryCodeModel : BaseModel
    {
        /// <summary>Short code, unique in the company (also the code used by the payroll / ERP), e.g. BASIC, HOUSING.</summary>
        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        /// <summary>The basic salary. One code per company.</summary>
        public bool IsBasic { get; set; }

        /// <summary>Inactive codes stay on the contracts that use them but can't be added to new ones.</summary>
        public bool IsActive { get; set; } = true;

        public int SortOrder { get; set; }
    }

    /// <summary>One line of a contract's salary: a salary code and its monthly amount.</summary>
    public class EmployeeContractSalaryLineModel : BaseModel
    {
        public int ContractId { get; set; }
        public EmployeeContractModel? Contract { get; set; }

        public int SalaryCodeId { get; set; }
        public SalaryCodeModel? SalaryCode { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }
    }

    // ====================================================================== probation

    public enum ProbationStatus
    {
        InProgress = 0,
        /// <summary>An evaluation is going through the approval workflow.</summary>
        UnderReview = 1,
        Confirmed = 2,
        Terminated = 3,
    }

    public enum ProbationRecommendation
    {
        Confirm = 0,
        Extend = 1,
        Terminate = 2,
    }

    /// <summary>Evaluation criterion of the probation template (HR setup).</summary>
    public class ProbationCriterionModel : BaseModel
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(300)]
        public string? Description { get; set; }

        /// <summary>1..100, relative.</summary>
        public int Weight { get; set; } = 1;

        public int SortOrder { get; set; }

        public bool IsActive { get; set; } = true;
    }

    /// <summary>The probation period of an employee (from the contract, or started by HR).</summary>
    public class ProbationModel : BaseModel
    {
        public int UserId { get; set; }

        public int? ContractId { get; set; }

        public DateTime StartDate { get; set; }

        /// <summary>Last day, extension included.</summary>
        public DateTime EndDate { get; set; }

        public DateTime OriginalEndDate { get; set; }

        public int ExtensionDays { get; set; }

        public ProbationStatus Status { get; set; } = ProbationStatus.InProgress;

        public DateTime? DecidedAt { get; set; }

        /// <summary>The end date the reminder to evaluate was sent for.</summary>
        public DateTime? ReminderSentFor { get; set; }

        public List<ProbationEvaluationModel> Evaluations { get; set; } = new();
    }

    /// <summary>An evaluation with a recommendation; approved through the workflow, then applied to the probation.</summary>
    public class ProbationEvaluationModel : BaseModel
    {
        public int ProbationId { get; set; }

        /// <summary>Who evaluated (the workflow requester).</summary>
        public int EvaluatorId { get; set; }

        public ProbationRecommendation Recommendation { get; set; }

        /// <summary>For Extend: days to add.</summary>
        public int? ExtendDays { get; set; }

        /// <summary>Weighted average of the scores, 0..100.</summary>
        [Column(TypeName = "decimal(5,1)")]
        public decimal OverallScore { get; set; }

        [MaxLength(1000)]
        public string? Comment { get; set; }

        public RequestStatus Status { get; set; } = RequestStatus.Pending;

        public int? ApprovedBy { get; set; }

        public DateTime? ApprovedOn { get; set; }

        [ForeignKey(nameof(ProbationId))]
        public ProbationModel? Probation { get; set; }

        public List<ProbationScoreModel> Scores { get; set; } = new();
    }

    public class ProbationScoreModel : BaseModel
    {
        public int EvaluationId { get; set; }

        public int CriterionId { get; set; }

        /// <summary>Copied when evaluated (the setup can change later).</summary>
        [MaxLength(100)]
        public string CriterionName { get; set; } = string.Empty;

        public int Weight { get; set; }

        /// <summary>1..5</summary>
        public int Score { get; set; }

        [MaxLength(300)]
        public string? Comment { get; set; }

        [ForeignKey(nameof(EvaluationId))]
        public ProbationEvaluationModel? Evaluation { get; set; }
    }
}
