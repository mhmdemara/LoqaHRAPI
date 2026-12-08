using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.Recruitment;

// =====================================================================================
//  Manpower planning + job requisitions.
//  Organisation data is REUSED from the current system (no duplicated tables):
//    company = tenant, branch = Branches.Id, department = the department code used by
//    AspNetUsers.DepartmentCode / DimensionModel, job title = AspNetUsers.JobName,
//    users (hiring manager, replaced employee...) = AspNetUsers.Id.
//  Grade / section / cost center do not exist in the current system: they are free text.
// =====================================================================================

/// <summary>Yearly (or periodic) headcount plan.</summary>
public class ManpowerPlanModel : BaseModel
{
    [StringLength(30)]
    public string PlanNumber { get; set; } = string.Empty;

    public int FiscalYear { get; set; }

    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    public ManpowerPlanStatus Status { get; set; } = ManpowerPlanStatus.Draft;

    [StringLength(2000)]
    public string? Justification { get; set; }

    public DateTime? ActivatedAt { get; set; }

    public int? ActivatedBy { get; set; }

    public virtual ICollection<ManpowerPlanLineModel> Lines { get; set; } = new List<ManpowerPlanLineModel>();
}

/// <summary>Headcount and budget of one job in one department (and optionally one branch).</summary>
public class ManpowerPlanLineModel : BaseModel
{
    public int PlanId { get; set; }

    public virtual ManpowerPlanModel? Plan { get; set; }

    /// <summary>Branches.Id (null = all branches).</summary>
    public int? BranchId { get; set; }

    [StringLength(50)]
    public string DepartmentCode { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Section { get; set; }

    [StringLength(120)]
    public string JobTitle { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Grade { get; set; }

    /// <summary>Maximum number of employees allowed for this job.</summary>
    public int ApprovedHeadcount { get; set; }

    /// <summary>How many hires are planned during the year.</summary>
    public int PlannedHires { get; set; }

    /// <summary>Annual hiring budget of the line (salaries + allowances of the new hires).</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal Budget { get; set; }

    [StringLength(50)]
    public string? CostCenter { get; set; }

    public HiringNeedReason NeedReason { get; set; } = HiringNeedReason.Expansion;

    [StringLength(500)]
    public string? Notes { get; set; }
}

/// <summary>Request from a department to hire (job requisition).</summary>
public class JobRequisitionModel : BaseModel
{
    [StringLength(30)]
    public string RequisitionNumber { get; set; } = string.Empty;

    public RequisitionStatus Status { get; set; } = RequisitionStatus.Draft;

    public RequisitionType RequestType { get; set; } = RequisitionType.NewPosition;

    public EmploymentType EmploymentType { get; set; } = EmploymentType.FullTime;

    // ---------------- organisation (reused reference data)
    public int? BranchId { get; set; }

    [StringLength(50)]
    public string DepartmentCode { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Section { get; set; }

    [StringLength(120)]
    public string JobTitle { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Grade { get; set; }

    /// <summary>AspNetUsers.Id of the hiring manager.</summary>
    public int? HiringManagerId { get; set; }

    /// <summary>AspNetUsers.Id of the direct manager of the new employee.</summary>
    public int? ReportingToId { get; set; }

    // ---------------- need
    public int Vacancies { get; set; } = 1;

    /// <summary>Replacement requests: employee being replaced (AspNetUsers.Id).</summary>
    public int? ReplacedEmployeeId { get; set; }

    [StringLength(500)]
    public string? ReplacementReason { get; set; }

    public DateTime? ExpectedJoiningDate { get; set; }

    [StringLength(150)]
    public string? WorkLocation { get; set; }

    [StringLength(150)]
    public string? WorkingSchedule { get; set; }

    // ---------------- requirements
    [StringLength(4000)]
    public string? JobDescription { get; set; }

    [StringLength(4000)]
    public string? Responsibilities { get; set; }

    [StringLength(2000)]
    public string? Qualifications { get; set; }

    public int? MinExperienceYears { get; set; }

    [StringLength(1000)]
    public string? Experience { get; set; }

    [StringLength(1000)]
    public string? Skills { get; set; }

    [StringLength(1000)]
    public string? Certifications { get; set; }

    [StringLength(500)]
    public string? Languages { get; set; }

    // ---------------- money
    [Column(TypeName = "decimal(18,2)")]
    public decimal? SalaryFrom { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? SalaryTo { get; set; }

    /// <summary>Monthly allowances per employee.</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal? Allowances { get; set; }

    /// <summary>Annual cost = (SalaryTo + Allowances) x 12 x Vacancies. Calculated by the server.</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal EstimatedCost { get; set; }

    [StringLength(50)]
    public string? CostCenter { get; set; }

    // ---------------- manpower plan check (BR-02)
    public int? PlanLineId { get; set; }

    public BudgetCheckStatus BudgetStatus { get; set; } = BudgetCheckStatus.NoPlan;

    /// <summary>
    /// True when the request goes over the approved headcount / budget. Usable in workflow
    /// conditions (e.g. an extra approval step "IsBudgetException == true").
    /// </summary>
    public bool IsBudgetException { get; set; }

    [StringLength(1000)]
    public string? ExceptionJustification { get; set; }

    // ---------------- follow up
    public DateTime? SubmittedAt { get; set; }

    public DateTime? ApprovedAt { get; set; }

    public int? ApprovedBy { get; set; }

    [StringLength(1000)]
    public string? LastDecisionReason { get; set; }

    /// <summary>WorkflowInstances.Id of the last submission.</summary>
    public int? WorkflowInstanceId { get; set; }

    /// <summary>Number of hired candidates (updated by the hiring step).</summary>
    public int FilledCount { get; set; }
}
