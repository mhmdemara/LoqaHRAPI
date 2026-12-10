using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using LoqaHR.Access.Enum;
using LoqaHR.Dtos.ViewModels;

namespace LoqaHR.Dtos.Evaluation360;

public class EvalCycleDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public EvalCycleStatus Status { get; set; }
    public int RatingScale { get; set; }
    public int MinRatersToShow { get; set; }
    public bool ShowResultsToEmployee { get; set; }
    public int? GoalCycleId { get; set; }
    public string? GoalCycleName { get; set; }
    public decimal GoalsWeight { get; set; }
    public DateTime? LaunchedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int ParticipantsCount { get; set; }
    public int AssignmentsCount { get; set; }
    public int SubmittedCount { get; set; }
    public decimal CompletionPercent { get; set; }
}

public class SaveEvalCycleDto
{
    /// <summary>0 = create.</summary>
    public int Id { get; set; }

    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    [Range(3, 10)]
    public int RatingScale { get; set; } = 5;

    [Range(1, 20)]
    public int MinRatersToShow { get; set; } = 3;

    public bool ShowResultsToEmployee { get; set; } = true;

    /// <summary>Goal cycle whose plan scores count in the final score (null = 360 only).</summary>
    public int? GoalCycleId { get; set; }

    /// <summary>0..100: share of the goals score in the final score.</summary>
    [Range(0, 100)]
    public decimal GoalsWeight { get; set; }
}

public class GenerateParticipantsDto
{
    public int CycleId { get; set; }

    /// <summary>Optional filters. All empty = every active employee whose job has an active template.</summary>
    public List<string>? JobNames { get; set; }
    public List<string>? DepartmentCodes { get; set; }
    public List<int>? EmployeeIds { get; set; }

    /// <summary>Re-generate employees already in the cycle (their assignments are rebuilt).</summary>
    public bool ReplaceExisting { get; set; }
}

public class GenerateParticipantsResultDto
{
    public int ParticipantsAdded { get; set; }
    public int ParticipantsReplaced { get; set; }
    public int AssignmentsAdded { get; set; }
    public List<string> EmployeesWithoutTemplate { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
}

public class EvalParticipantFilterDto : BaseFilterDto
{
    public int CycleId { get; set; }
    public string? Search { get; set; }
    public EvalParticipantStatus? Status { get; set; }
    public string? DepartmentCode { get; set; }
}

public class EvalParticipantDto
{
    public int Id { get; set; }
    public int CycleId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
    public string? JobName { get; set; }
    public string? DepartmentCode { get; set; }
    public int TemplateId { get; set; }
    public string? TemplateName { get; set; }
    public string? ManagerName { get; set; }
    public EvalParticipantStatus Status { get; set; }
    public int TotalRaters { get; set; }
    public int SubmittedRaters { get; set; }
    public decimal? FinalScore { get; set; }
}

public class EvalAssignmentDto
{
    public int Id { get; set; }
    public int ParticipantId { get; set; }
    public int RaterId { get; set; }
    public string RaterName { get; set; } = string.Empty;
    public string? RaterJobName { get; set; }
    public EvalRaterType RaterType { get; set; }
    public EvalAssignmentStatus Status { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public bool IsManual { get; set; }
}

public class AddEvalAssignmentDto
{
    public int ParticipantId { get; set; }
    public int RaterId { get; set; }
    public EvalRaterType RaterType { get; set; }
}

public class EvalRaterTypeProgressDto
{
    public EvalRaterType RaterType { get; set; }
    public int Total { get; set; }
    public int Submitted { get; set; }
}

public class EvalCycleDashboardDto
{
    public EvalCycleDto Cycle { get; set; } = new();
    public int ParticipantsCount { get; set; }
    public int CompletedParticipants { get; set; }
    public int InProgressParticipants { get; set; }
    public int PendingParticipants { get; set; }
    public int AssignmentsTotal { get; set; }
    public int AssignmentsSubmitted { get; set; }
    public decimal? AverageFinalScore { get; set; }
    public List<EvalRaterTypeProgressDto> ByRaterType { get; set; } = new();

    /// <summary>Participants that do not reach the template MinRaters for a rater group.</summary>
    public List<string> Warnings { get; set; } = new();
}
