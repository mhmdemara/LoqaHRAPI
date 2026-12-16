using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.EmployeeRecords;

namespace LoqaHR.Access.Models.Attendance
{
    // =====================================================================================
    //  Attendance deductions / additions sent to payroll (D365 MSTPayrollTransactionsHeader).
    //
    //  Setup (HR):
    //    AttendancePayCode  – a payroll transaction type, same as D365 MZYPayTransSetUp: its code is the D365
    //                          transaction type, and its lines say which salary items (and what % of each) make
    //                          the day value the deduction / addition is calculated on.
    //    AttendancePayRule  – a condition on an attendance event (late 15–30 min, absence…) and, per occurrence
    //                          in the month, what it costs (% of a day, days, or the minutes themselves).
    //
    //  Monthly run (HR): generated from the approved timesheets of the month, one line per employee and pay code
    //  (with the events behind it), reviewed / adjusted, approved, then sent to D365 – one D365 document per
    //  pay code, retry-safe through its ExternalReference.
    // =====================================================================================

    public enum AttendancePayType
    {
        Deduction = 0,
        Earning = 1,
    }

    /// <summary>Payroll transaction type (mirror of D365 MZYPayTransSetUp).</summary>
    public class AttendancePayCodeModel : BaseModel
    {
        /// <summary>The D365 transaction type (MZYPayTransSetUp.PayCodeId). Unique in the company.</summary>
        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public AttendancePayType Type { get; set; }

        /// <summary>Multiplier on the calculated amount (e.g. 1.5 for overtime). 1 = none.</summary>
        [Column(TypeName = "decimal(6,2)")]
        public decimal Rate { get; set; } = 1;

        /// <summary>Day value = sum of the salary items' percentages / this many days (30 by default, like the labor law).</summary>
        public int MonthDays { get; set; } = 30;

        /// <summary>Most a month's line can reach, in days of the day value. Null = no limit.</summary>
        [Column(TypeName = "decimal(6,2)")]
        public decimal? MaxDaysPerMonth { get; set; }

        public bool IsActive { get; set; } = true;

        public List<AttendancePayCodeLineModel> Lines { get; set; } = new();
    }

    /// <summary>A salary item of a pay code and the percentage of it that goes into the day value (mirror of MZYPayTransSetUpLines).</summary>
    public class AttendancePayCodeLineModel : BaseModel
    {
        public int PayCodeId { get; set; }
        public AttendancePayCodeModel? PayCode { get; set; }

        public int SalaryCodeId { get; set; }
        public SalaryCodeModel? SalaryCode { get; set; }

        /// <summary>0..100</summary>
        [Column(TypeName = "decimal(6,2)")]
        public decimal Percent { get; set; }
    }

    public enum AttendanceEventType
    {
        /// <summary>Minutes = late minutes of the day (after grace / flexible start).</summary>
        Late = 0,
        /// <summary>Minutes = early leave minutes of the day.</summary>
        EarlyLeave = 1,
        /// <summary>A scheduled day with no punch, leave or holiday.</summary>
        Absence = 2,
        /// <summary>A day with a check-in and no check-out.</summary>
        MissingPunch = 3,
        /// <summary>Minutes = approved overtime of the day.</summary>
        Overtime = 4,
        /// <summary>Minutes = approved on-call time of the day.</summary>
        OnCall = 5,
    }

    public enum AttendanceRuleAction
    {
        /// <summary>Counts as an occurrence but costs nothing (e.g. first time = warning).</summary>
        None = 0,
        /// <summary>Value = % of the day value.</summary>
        DayPercent = 1,
        /// <summary>Value = days of the day value.</summary>
        Days = 2,
        /// <summary>The event's own minutes × Value (1 = minute for minute, 1.5 for overtime…), priced on the day's scheduled length.</summary>
        ActualMinutes = 3,
    }

    /// <summary>
    /// A condition on one attendance event of a day (minutes between From and To, inclusive) and its cost per occurrence
    /// in the month. When several rules of the same event type match a day, the one with the highest FromMinutes wins.
    /// </summary>
    public class AttendancePayRuleModel : BaseModel
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public AttendanceEventType EventType { get; set; }

        /// <summary>Ignored for Absence / MissingPunch.</summary>
        public int FromMinutes { get; set; }

        /// <summary>Null = no upper limit. Ignored for Absence / MissingPunch.</summary>
        public int? ToMinutes { get; set; }

        public int PayCodeId { get; set; }
        public AttendancePayCodeModel? PayCode { get; set; }

        public bool IsActive { get; set; } = true;

        /// <summary>Cost of the 1st, 2nd… occurrence. Occurrences past the last step use the last step.</summary>
        public List<AttendancePayRuleStepModel> Steps { get; set; } = new();
    }

    public class AttendancePayRuleStepModel : BaseModel
    {
        public int RuleId { get; set; }
        public AttendancePayRuleModel? Rule { get; set; }

        /// <summary>1 = first occurrence in the month.</summary>
        public int Occurrence { get; set; }

        public AttendanceRuleAction Action { get; set; }

        [Column(TypeName = "decimal(8,2)")]
        public decimal Value { get; set; }
    }

    public enum AttendancePayrollRunStatus
    {
        /// <summary>Generated; HR can regenerate, adjust and exclude lines.</summary>
        Draft = 0,
        /// <summary>Approved by HR; ready to send.</summary>
        Approved = 1,
        /// <summary>Every line to send is in D365.</summary>
        Sent = 2,
        /// <summary>Some pay codes were refused by D365; fix and send again.</summary>
        PartiallySent = 3,
    }

    public enum AttendancePayrollErpStatus
    {
        NotSent = 0,
        Sent = 1,
        Failed = 2,
        /// <summary>Excluded or zero amount: nothing to send.</summary>
        Skipped = 3,
    }

    /// <summary>The attendance payroll of one month (header, like D365 MSTPayrollTransactionsHeader). One per company and month.</summary>
    public class AttendancePayrollRunModel : BaseModel
    {
        /// <summary>ATT-yyyyMM</summary>
        [Required, MaxLength(30)]
        public string RunNumber { get; set; } = string.Empty;

        public int Year { get; set; }
        public int Month { get; set; }

        public AttendancePayrollRunStatus Status { get; set; } = AttendancePayrollRunStatus.Draft;

        [MaxLength(500)]
        public string? Notes { get; set; }

        public DateTime GeneratedAt { get; set; }
        public int? GeneratedBy { get; set; }

        public DateTime? ApprovedAt { get; set; }
        public int? ApprovedBy { get; set; }

        public DateTime? SentAt { get; set; }
        public int? SentBy { get; set; }

        public List<AttendancePayrollLineModel> Lines { get; set; } = new();
    }

    /// <summary>One employee and pay code in a month's run (like an MSTPayrollTransactions line).</summary>
    public class AttendancePayrollLineModel : BaseModel
    {
        public int RunId { get; set; }
        public AttendancePayrollRunModel? Run { get; set; }

        public int UserId { get; set; }

        [ForeignKey(nameof(UserId))]
        public AppUser? User { get; set; }

        /// <summary>Employee code (D365 personnel number) at generation.</summary>
        [MaxLength(50)]
        public string? WorkerCode { get; set; }

        public int PayCodeId { get; set; }
        public AttendancePayCodeModel? PayCode { get; set; }

        public AttendancePayType Type { get; set; }

        /// <summary>Number of events behind the line (warnings included).</summary>
        public int Occurrences { get; set; }

        /// <summary>Days charged by DayPercent / Days steps.</summary>
        [Column(TypeName = "decimal(8,2)")]
        public decimal Days { get; set; }

        /// <summary>Minutes charged by ActualMinutes steps.</summary>
        public int Minutes { get; set; }

        /// <summary>Day value used (salary items × % / MonthDays).</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal DayValue { get; set; }

        /// <summary>Amount from the rules (after Rate and the monthly cap).</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal CalculatedAmount { get; set; }

        /// <summary>Amount that goes to payroll (= CalculatedAmount unless HR changed it).</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        public bool IsAdjusted { get; set; }

        public bool IsExcluded { get; set; }

        [MaxLength(500)]
        public string? Notes { get; set; }

        public AttendancePayrollErpStatus ErpStatus { get; set; } = AttendancePayrollErpStatus.NotSent;

        /// <summary>D365 TransactionCodeId of the document the line went into.</summary>
        [MaxLength(30)]
        public string? ErpTransactionCodeId { get; set; }

        [MaxLength(1000)]
        public string? ErpMessage { get; set; }

        public List<AttendancePayrollEventModel> Events { get; set; } = new();
    }

    /// <summary>A day's event behind a line, and what the matching rule step charged for it.</summary>
    public class AttendancePayrollEventModel : BaseModel
    {
        public int LineId { get; set; }
        public AttendancePayrollLineModel? Line { get; set; }

        public DateTime Date { get; set; }

        public AttendanceEventType EventType { get; set; }

        public int? RuleId { get; set; }

        [MaxLength(100)]
        public string? RuleName { get; set; }

        /// <summary>Minutes of the event (late / early / overtime minutes; 0 for absence / missing punch).</summary>
        public int EventMinutes { get; set; }

        /// <summary>Scheduled minutes of the day (prices ActualMinutes).</summary>
        public int ScheduledMinutes { get; set; }

        /// <summary>1 = first occurrence of the rule in the month.</summary>
        public int Occurrence { get; set; }

        public AttendanceRuleAction Action { get; set; }

        [Column(TypeName = "decimal(8,2)")]
        public decimal Value { get; set; }

        [Column(TypeName = "decimal(8,2)")]
        public decimal Days { get; set; }

        public int Minutes { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }
    }
}
