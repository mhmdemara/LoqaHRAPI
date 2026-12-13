using System;
using System.Collections.Generic;

namespace LoqaHR.Dtos.Reports
{
    public class CountRow
    {
        public string Key { get; set; } = string.Empty;
        public int Count { get; set; }
        public decimal Percent { get; set; }
    }

    // ====================================================================== headcount

    public class HeadcountDto
    {
        public DateTime Date { get; set; }
        public int Total { get; set; }
        public int Saudi { get; set; }
        public int NonSaudi { get; set; }
        public int Male { get; set; }
        public int Female { get; set; }
        public decimal AverageAge { get; set; }
        public decimal AverageService { get; set; }
        public int HiresLast12 { get; set; }
        public int ExitsLast12 { get; set; }
        public List<CountRow> ByDepartment { get; set; } = new();
        public List<CountRow> ByNationality { get; set; } = new();
        public List<CountRow> ByAge { get; set; } = new();
        public List<CountRow> ByService { get; set; } = new();
        public List<CountRow> ByContract { get; set; } = new();

        /// <summary>Month-end headcount of the last 12 months.</summary>
        public List<MonthPoint> Trend { get; set; } = new();
        public int MissingNationality { get; set; }
        public int MissingBirthDate { get; set; }
        public int InactiveWithoutExitDate { get; set; }
    }

    public class MonthPoint
    {
        /// <summary>yyyy-MM</summary>
        public string Month { get; set; } = string.Empty;
        public decimal Value { get; set; }
    }

    // ====================================================================== turnover

    public class TurnoverMonthDto
    {
        public string Month { get; set; } = string.Empty;
        public int Opening { get; set; }
        public int Closing { get; set; }
        public decimal Average { get; set; }
        public int Hires { get; set; }
        public int Exits { get; set; }
        public int Voluntary { get; set; }
        public int Involuntary { get; set; }
        public decimal Rate { get; set; }
    }

    public class TurnoverDeptDto
    {
        public string Department { get; set; } = string.Empty;
        public decimal AverageHeadcount { get; set; }
        public int Hires { get; set; }
        public int Exits { get; set; }
        public int Voluntary { get; set; }
        public decimal Rate { get; set; }
    }

    public class TurnoverDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public decimal AverageHeadcount { get; set; }
        public int Hires { get; set; }
        public int Exits { get; set; }
        public int Voluntary { get; set; }
        public int Involuntary { get; set; }
        public int Other { get; set; }

        /// <summary>Exits / average headcount × 100 for the period.</summary>
        public decimal Rate { get; set; }
        public decimal VoluntaryRate { get; set; }

        /// <summary>The period's rate scaled to 12 months.</summary>
        public decimal AnnualizedRate { get; set; }

        /// <summary>Exits with less than one year of service.</summary>
        public int EarlyExits { get; set; }
        public decimal AverageServiceOfLeavers { get; set; }
        public decimal SaudiRate { get; set; }
        public decimal NonSaudiRate { get; set; }
        public List<TurnoverMonthDto> Months { get; set; } = new();
        public List<TurnoverDeptDto> Departments { get; set; } = new();
        public List<CountRow> Reasons { get; set; } = new();
    }

    // ====================================================================== Nitaqat

    public class NitaqatEmployeeDto
    {
        public int UserId { get; set; }
        public string? Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Department { get; set; }
        public string? Nationality { get; set; }
        public bool IsDisabled { get; set; }
        public decimal TotalSalary { get; set; }
        public decimal Weight { get; set; }

        /// <summary>Full, Disabled, LowSalaryHalf, LowSalaryNone, NonSaudi.</summary>
        public string Rule { get; set; } = string.Empty;
    }

    public class NitaqatDto
    {
        public DateTime Date { get; set; }
        public int Employees { get; set; }
        public int SaudiHeads { get; set; }
        public decimal SaudiWeighted { get; set; }
        public int NonSaudi { get; set; }

        /// <summary>Weighted Saudis / (weighted Saudis + non-Saudis) × 100.</summary>
        public decimal Ratio { get; set; }

        /// <summary>NotSet, Red, LowGreen, MidGreen, HighGreen, Platinum.</summary>
        public string Band { get; set; } = string.Empty;
        public string? NextBand { get; set; }
        public decimal? NextBandRatio { get; set; }

        /// <summary>Saudis (full count) to hire to reach the next band, other things equal.</summary>
        public int? SaudisToNextBand { get; set; }

        /// <summary>Full-count Saudis who could leave while the company stays in its current band (safety margin).</summary>
        public int? MarginSaudis { get; set; }
        public int LowSalarySaudis { get; set; }
        public int DisabledSaudis { get; set; }
        public int MissingNationality { get; set; }
        public Dictionary<string, int> Thresholds { get; set; } = new();
        public List<MonthPoint> Trend { get; set; } = new();
        public List<CountRow> ByDepartment { get; set; } = new();
        public List<NitaqatEmployeeDto> Saudis { get; set; } = new();
    }

    // ====================================================================== payroll

    public class PayrollDeptDto
    {
        public string Department { get; set; } = string.Empty;
        public int Employees { get; set; }
        public decimal Basic { get; set; }
        public decimal Total { get; set; }
        public decimal Average { get; set; }
        public Dictionary<string, decimal> Lines { get; set; } = new();
    }

    public class PayrollDto
    {
        public int Employees { get; set; }
        public decimal TotalBasic { get; set; }
        public decimal Total { get; set; }
        public decimal Average { get; set; }
        public decimal AverageSaudi { get; set; }
        public decimal AverageNonSaudi { get; set; }
        public decimal AverageMale { get; set; }
        public decimal AverageFemale { get; set; }
        public int WithoutSalary { get; set; }
        public List<string> Codes { get; set; } = new();
        public Dictionary<string, decimal> ByCode { get; set; } = new();
        public List<PayrollDeptDto> Departments { get; set; } = new();
        public List<CountRow> Bands { get; set; } = new();
    }

    // ====================================================================== learning and talent

    public class LearningTalentDto
    {
        public int Year { get; set; }
        public decimal TrainingHours { get; set; }
        public decimal HoursPerEmployee { get; set; }
        public int TrainedEmployees { get; set; }
        public decimal TrainedPercent { get; set; }
        public int MandatoryAssignments { get; set; }
        public decimal MandatoryCompliance { get; set; }
        public List<DeptHoursDto> HoursByDepartment { get; set; } = new();
        public List<MonthPoint> HoursTrend { get; set; } = new();
        public string? ReviewName { get; set; }
        public int[] NineBox { get; set; } = new int[10];
        public int KeyTalents { get; set; }
        public int KeyTalentsAtRisk { get; set; }
        public int CriticalPositions { get; set; }
        public decimal SuccessionCoverage { get; set; }
        public int InternalMoves { get; set; }
    }

    public class DeptHoursDto
    {
        public string Department { get; set; } = string.Empty;
        public int Employees { get; set; }
        public decimal Hours { get; set; }
        public decimal PerEmployee { get; set; }
    }

    // ====================================================================== workforce data

    public class WorkforceRowDto
    {
        public int UserId { get; set; }
        public string? Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Department { get; set; }
        public string? Nationality { get; set; }
        public bool IsDisabled { get; set; }
        public bool IsSaudi { get; set; }
    }

    public class SaveWorkforceDto
    {
        public List<WorkforceRowDto> Rows { get; set; } = new();
    }

    // ====================================================================== report builder

    public class DatasetFieldDto
    {
        public string Key { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string[]? Options { get; set; }
    }

    public class DatasetDto
    {
        public string Key { get; set; } = string.Empty;
        public string? DateField { get; set; }
        public List<DatasetFieldDto> Fields { get; set; } = new();
    }

    public class ReportFilterDto
    {
        public string Field { get; set; } = string.Empty;

        /// <summary>eq, neq, contains, notContains, gt, gte, lt, lte, between, in, empty, notEmpty, true, false, lastDays.</summary>
        public string Op { get; set; } = "eq";
        public string? Value { get; set; }
        public string? Value2 { get; set; }
        public List<string>? Values { get; set; }
    }

    public class ReportGroupDto
    {
        public string Field { get; set; } = string.Empty;

        /// <summary>Dates: day, month, quarter, year.</summary>
        public string? Grain { get; set; }
    }

    public class ReportAggregateDto
    {
        /// <summary>Empty with count = count of rows.</summary>
        public string? Field { get; set; }

        /// <summary>count, countDistinct, sum, avg, min, max.</summary>
        public string Fn { get; set; } = "count";
    }

    public class ReportSortDto
    {
        /// <summary>A column key of the result.</summary>
        public string Key { get; set; } = string.Empty;
        public bool Desc { get; set; }
    }

    public class ReportChartDto
    {
        /// <summary>none, bar, line, pie.</summary>
        public string Type { get; set; } = "none";
    }

    public class ReportConfigDto
    {
        public string Dataset { get; set; } = string.Empty;
        public List<string> Fields { get; set; } = new();
        public List<ReportFilterDto> Filters { get; set; } = new();
        public List<ReportGroupDto> GroupBy { get; set; } = new();
        public List<ReportAggregateDto> Aggregates { get; set; } = new();
        public List<ReportSortDto> Sort { get; set; } = new();
        public int Limit { get; set; } = 1000;
        public ReportChartDto Chart { get; set; } = new();
        public string? From { get; set; }
        public string? To { get; set; }
    }

    public class ReportColumnDto
    {
        public string Key { get; set; } = string.Empty;
        public string? Field { get; set; }
        public string Type { get; set; } = "Text";
        public string? Fn { get; set; }
        public string? Grain { get; set; }
    }

    public class ReportResultDto
    {
        public List<ReportColumnDto> Columns { get; set; } = new();
        public List<object?[]> Rows { get; set; } = new();

        /// <summary>Rows before the limit.</summary>
        public int Total { get; set; }
        public bool Truncated { get; set; }
    }

    public class ReportDefinitionDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Dataset { get; set; } = string.Empty;
        public ReportConfigDto Config { get; set; } = new();
        public bool IsShared { get; set; }
        public bool IsMine { get; set; }
        public string? OwnerName { get; set; }
        public DateTime? LastRunAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class SaveReportDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsShared { get; set; }
        public ReportConfigDto Config { get; set; } = new();
    }

    // ====================================================================== BI feed

    public class BiKeyDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Prefix { get; set; } = string.Empty;
        public List<string> Datasets { get; set; } = new();
        public DateTime CreatedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public DateTime? LastUsedAt { get; set; }
        public DateTime? RevokedAt { get; set; }
        public string? CreatedByName { get; set; }
    }

    public class CreateBiKeyDto
    {
        public string Name { get; set; } = string.Empty;
        public List<string> Datasets { get; set; } = new();
        public int? ValidDays { get; set; }
    }

    /// <summary>The new key: shown once.</summary>
    public class BiKeyCreatedDto
    {
        public BiKeyDto Key { get; set; } = new();
        public string Secret { get; set; } = string.Empty;
    }
}
