using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.EmployeeRecords;

namespace LoqaHR.Dtos.Employee
{
    // ====================================================================== setup (request-types pattern)

    public class CreateEmployeeDocumentType
    {
        public string? Name { get; set; }
        public bool RequiresExpiry { get; set; }
        public int AlertDaysBefore { get; set; } = 30;
        public bool IsMandatory { get; set; }
        public bool IsProfessionalLicense { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateEmployeeDocumentType : CreateEmployeeDocumentType
    {
        public int Id { get; set; }
    }

    public class EmployeeDocumentTypeDto : UpdateEmployeeDocumentType
    {
    }

    public class CreateProbationCriterion
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public int Weight { get; set; } = 1;
        public int SortOrder { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateProbationCriterion : CreateProbationCriterion
    {
        public int Id { get; set; }
    }

    public class ProbationCriterionDto : UpdateProbationCriterion
    {
    }

    // ====================================================================== documents

    public enum DocumentState
    {
        NoExpiry = 0,
        Valid = 1,
        ExpiringSoon = 2,
        Expired = 3,
    }

    /// <summary>Dates "yyyy-MM-dd".</summary>
    public class SaveEmployeeDocument
    {
        public int? Id { get; set; }
        public int UserId { get; set; }
        public int DocumentTypeId { get; set; }
        public string? Number { get; set; }
        public string? IssueDate { get; set; }
        public string? ExpiryDate { get; set; }
        public string? IssuePlace { get; set; }
        public string? Notes { get; set; }
    }

    public class EmployeeDocumentDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public string? DepartmentCode { get; set; }
        public int DocumentTypeId { get; set; }
        public string? DocumentTypeName { get; set; }
        public string? Number { get; set; }
        public DateTime? IssueDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public string? IssuePlace { get; set; }
        public string? Notes { get; set; }
        public int? FileId { get; set; }
        public string? FileName { get; set; }
        public DocumentState State { get; set; }

        /// <summary>Negative when expired.</summary>
        public int? DaysLeft { get; set; }
    }

    /// <summary>An active employee without a mandatory document.</summary>
    public class MissingDocumentDto
    {
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public string? DepartmentCode { get; set; }
        public List<string> Missing { get; set; } = new();
    }

    public class DocumentsSummaryDto
    {
        public int Total { get; set; }
        public int Expired { get; set; }
        public int ExpiringSoon { get; set; }
        public int EmployeesMissingMandatory { get; set; }
    }

    // ====================================================================== contracts

    public class SaveEmployeeContract
    {
        public int? Id { get; set; }
        public int UserId { get; set; }
        public string? ContractNumber { get; set; }
        public ContractKind Kind { get; set; }
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }
        public int ProbationDays { get; set; }
        public string? JobTitle { get; set; }

        /// <summary>Annual leave type (LeaveTypes). Null on a new contract = the employee's current one.</summary>
        public int? LeaveTypeId { get; set; }

        /// <summary>Salary details: one line per salary code. When there are lines, one must be the basic salary.</summary>
        public List<SalaryLineInput>? SalaryLines { get; set; }
        public string? Notes { get; set; }
    }

    public class RenewEmployeeContract
    {
        public int ContractId { get; set; }
        public string? ContractNumber { get; set; }
        public ContractKind Kind { get; set; }
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }

        /// <summary>The new salary details; null = same as the renewed contract.</summary>
        public List<SalaryLineInput>? SalaryLines { get; set; }

        /// <summary>Annual leave type; null = same as the renewed contract.</summary>
        public int? LeaveTypeId { get; set; }
        public string? JobTitle { get; set; }
        public string? Notes { get; set; }
    }

    public class EndEmployeeContract
    {
        public int ContractId { get; set; }
        public string? EndDate { get; set; }
        public string? Notes { get; set; }
    }

    public class EmployeeContractDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public string? DepartmentCode { get; set; }
        public string ContractNumber { get; set; } = "";
        public ContractKind Kind { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int ProbationDays { get; set; }
        public string? JobTitle { get; set; }
        public int? LeaveTypeId { get; set; }
        public string? LeaveTypeName { get; set; }

        /// <summary>Salary details, basic salary first.</summary>
        public List<SalaryLineDto> SalaryLines { get; set; } = new();

        /// <summary>Amount of the basic-salary line (null when the contract has no salary details).</summary>
        public decimal? BasicSalary { get; set; }

        /// <summary>Sum of the other lines (allowances).</summary>
        public decimal? AllowancesTotal { get; set; }
        public decimal? TotalSalary { get; set; }
        public ContractStatus Status { get; set; }

        /// <summary>Active, but the end date has passed.</summary>
        public bool IsExpired { get; set; }
        public int? DaysLeft { get; set; }
        public int? RenewedFromId { get; set; }
        public string? Notes { get; set; }
        public int? FileId { get; set; }
        public string? FileName { get; set; }
    }

    // ====================================================================== probation

    public class StartProbation
    {
        public int UserId { get; set; }
        public string? StartDate { get; set; }
        public int Days { get; set; } = 90;
    }

    public class ProbationScoreInput
    {
        public int CriterionId { get; set; }
        public int Score { get; set; }
        public string? Comment { get; set; }
    }

    public class EvaluateProbation
    {
        public int ProbationId { get; set; }
        public ProbationRecommendation Recommendation { get; set; }
        public int? ExtendDays { get; set; }
        public string? Comment { get; set; }
        public List<ProbationScoreInput>? Scores { get; set; }
    }

    public class ProbationScoreDto
    {
        public int CriterionId { get; set; }
        public string CriterionName { get; set; } = "";
        public int Weight { get; set; }
        public int Score { get; set; }
        public string? Comment { get; set; }
    }

    public class ProbationEvaluationDto
    {
        public int Id { get; set; }
        public string? EvaluatorName { get; set; }
        public ProbationRecommendation Recommendation { get; set; }
        public int? ExtendDays { get; set; }
        public decimal OverallScore { get; set; }
        public string? Comment { get; set; }
        public RequestStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ApprovedOn { get; set; }
        public List<ProbationScoreDto> Scores { get; set; } = new();
    }

    public class ProbationDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? WorkerCode { get; set; }
        public string? WorkerName { get; set; }
        public string? DepartmentCode { get; set; }
        public string? ManagerName { get; set; }
        public int? ContractId { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public DateTime OriginalEndDate { get; set; }
        public int ExtensionDays { get; set; }
        public ProbationStatus Status { get; set; }
        public int DaysLeft { get; set; }
        public int TotalDays { get; set; }
        public DateTime? DecidedAt { get; set; }
        public bool CanEvaluate { get; set; }
        public decimal? LastScore { get; set; }
        public List<ProbationEvaluationDto> Evaluations { get; set; } = new();
    }

    // ====================================================================== salary codes

    public class SalaryLineInput
    {
        public int SalaryCodeId { get; set; }
        public decimal Amount { get; set; }
    }

    public class SalaryLineDto
    {
        public int SalaryCodeId { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public bool IsBasic { get; set; }
        public decimal Amount { get; set; }
    }

    public class CreateSalaryCode
    {
        public string? Code { get; set; }
        public string? Name { get; set; }

        /// <summary>Makes this code the basic salary (the previous basic code stops being it).</summary>
        public bool IsBasic { get; set; }
        public bool IsActive { get; set; } = true;
        public int SortOrder { get; set; }
    }

    public class UpdateSalaryCode : CreateSalaryCode
    {
        public int Id { get; set; }
    }

    public class SalaryCodeDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public bool IsBasic { get; set; }
        public bool IsActive { get; set; }
        public int SortOrder { get; set; }

        /// <summary>Number of contracts using the code (a used code can be deactivated, not deleted).</summary>
        public int ContractsCount { get; set; }
    }

    /// <summary>An employee's salary on a date (from the active contract): for deductions and reports.</summary>
    public class EmployeeSalaryDto
    {
        public int UserId { get; set; }
        public int? ContractId { get; set; }
        public decimal BasicSalary { get; set; }
        public decimal AllowancesTotal { get; set; }
        public decimal TotalSalary { get; set; }
        public List<SalaryLineDto> Lines { get; set; } = new();
    }

    // ====================================================================== contracts import (Excel)

    public class ContractImportRowDto
    {
        /// <summary>Line number in the Excel sheet.</summary>
        public int Row { get; set; }
        public string? EmployeeCode { get; set; }
        public string? ContractNumber { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    public class ContractImportResultDto
    {
        public int Total { get; set; }
        public int Valid { get; set; }
        public int Created { get; set; }

        /// <summary>The contracts were saved (all rows valid and import, not only check).</summary>
        public bool Applied { get; set; }
        public List<ContractImportRowDto> Rows { get; set; } = new();
    }
}
