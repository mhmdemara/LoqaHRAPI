using LoqaHR.Access.Models.Attendance;

namespace LoqaHR.Dtos.Attendance
{
    // ================================================================ setup: pay codes (like D365 MZYPayTransSetUp)

    public class SavePayCodeLine
    {
        public int SalaryCodeId { get; set; }
        /// <summary>0..100</summary>
        public decimal Percent { get; set; }
    }

    public class SaveAttendancePayCode
    {
        public int? Id { get; set; }
        /// <summary>The D365 transaction type (MZYPayTransSetUp.PayCodeId).</summary>
        public string? Code { get; set; }
        public string? Name { get; set; }
        public AttendancePayType Type { get; set; }
        public decimal Rate { get; set; } = 1;
        public int MonthDays { get; set; } = 30;
        public decimal? MaxDaysPerMonth { get; set; }
        public bool IsActive { get; set; } = true;
        public List<SavePayCodeLine>? Lines { get; set; }
    }

    public class PayCodeLineDto
    {
        public int SalaryCodeId { get; set; }
        public string? SalaryCode { get; set; }
        public string? SalaryCodeName { get; set; }
        public decimal Percent { get; set; }
    }

    public class AttendancePayCodeDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public AttendancePayType Type { get; set; }
        public decimal Rate { get; set; }
        public int MonthDays { get; set; }
        public decimal? MaxDaysPerMonth { get; set; }
        public bool IsActive { get; set; }
        public List<PayCodeLineDto> Lines { get; set; } = new();
        /// <summary>Rules that use the code (it can't be deleted while used).</summary>
        public int UsedInRules { get; set; }
    }

    // ================================================================ setup: rules

    public class SavePayRuleStep
    {
        public int Occurrence { get; set; }
        public AttendanceRuleAction Action { get; set; }
        public decimal Value { get; set; }
    }

    public class SaveAttendancePayRule
    {
        public int? Id { get; set; }
        public string? Name { get; set; }
        public AttendanceEventType EventType { get; set; }
        public int FromMinutes { get; set; }
        public int? ToMinutes { get; set; }
        public int PayCodeId { get; set; }
        public bool IsActive { get; set; } = true;
        public List<SavePayRuleStep>? Steps { get; set; }
    }

    public class PayRuleStepDto
    {
        public int Occurrence { get; set; }
        public AttendanceRuleAction Action { get; set; }
        public decimal Value { get; set; }
    }

    public class AttendancePayRuleDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public AttendanceEventType EventType { get; set; }
        public int FromMinutes { get; set; }
        public int? ToMinutes { get; set; }
        public int PayCodeId { get; set; }
        public string? PayCode { get; set; }
        public string? PayCodeName { get; set; }
        public AttendancePayType PayType { get; set; }
        public bool IsActive { get; set; }
        public List<PayRuleStepDto> Steps { get; set; } = new();
    }

    // ================================================================ monthly runs

    public class GenerateAttendancePayroll
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public string? Notes { get; set; }
    }

    public class AttendancePayrollRunAction
    {
        public int Id { get; set; }
    }

    public class SendAttendancePayroll
    {
        public int Id { get; set; }
        /// <summary>Activate the documents in D365 as they are created (otherwise payroll activates them there).</summary>
        public bool Activate { get; set; }
    }

    public class UpdateAttendancePayrollLine
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public bool IsExcluded { get; set; }
        public string? Notes { get; set; }
    }

    public class AttendancePayrollRunDto
    {
        public int Id { get; set; }
        public string RunNumber { get; set; } = "";
        public int Year { get; set; }
        public int Month { get; set; }
        public AttendancePayrollRunStatus Status { get; set; }
        public string? Notes { get; set; }
        public DateTime GeneratedAt { get; set; }
        public string? GeneratedByName { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? ApprovedByName { get; set; }
        public DateTime? SentAt { get; set; }
        public int Employees { get; set; }
        public int LinesCount { get; set; }
        public decimal TotalDeductions { get; set; }
        public decimal TotalEarnings { get; set; }
        public int SentLines { get; set; }
        public int FailedLines { get; set; }
    }

    public class AttendancePayrollLineDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public string? DepartmentCode { get; set; }
        public int PayCodeId { get; set; }
        public string? PayCode { get; set; }
        public string? PayCodeName { get; set; }
        public AttendancePayType Type { get; set; }
        public int Occurrences { get; set; }
        public decimal Days { get; set; }
        public int Minutes { get; set; }
        public decimal DayValue { get; set; }
        public decimal CalculatedAmount { get; set; }
        public decimal Amount { get; set; }
        public bool IsAdjusted { get; set; }
        public bool IsExcluded { get; set; }
        public string? Notes { get; set; }
        public AttendancePayrollErpStatus ErpStatus { get; set; }
        public string? ErpTransactionCodeId { get; set; }
        public string? ErpMessage { get; set; }
    }

    public class AttendancePayrollRunDetailsDto : AttendancePayrollRunDto
    {
        public List<AttendancePayrollLineDto> Lines { get; set; } = new();
    }

    public class AttendancePayrollEventDto
    {
        public DateTime Date { get; set; }
        public AttendanceEventType EventType { get; set; }
        public string? RuleName { get; set; }
        public int EventMinutes { get; set; }
        public int ScheduledMinutes { get; set; }
        public int Occurrence { get; set; }
        public AttendanceRuleAction Action { get; set; }
        public decimal Value { get; set; }
        public decimal Days { get; set; }
        public int Minutes { get; set; }
        public decimal Amount { get; set; }
    }

    /// <summary>Result of a generation: what was produced and who was left out and why.</summary>
    public class AttendancePayrollGenerateResult
    {
        public int RunId { get; set; }
        public int Employees { get; set; }
        public int Lines { get; set; }
        /// <summary>Lines that kept HR's amount / exclusion from the previous generation.</summary>
        public int KeptAdjustments { get; set; }
        public List<string> NotApproved { get; set; } = new();
        public List<string> NoSalary { get; set; } = new();
        public List<string> NoCode { get; set; } = new();
    }
}
