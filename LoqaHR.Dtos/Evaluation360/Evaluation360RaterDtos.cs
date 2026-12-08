using System;
using System.Collections.Generic;
using LoqaHR.Access.Enum;

namespace LoqaHR.Dtos.Evaluation360;

// ------------------------------- Rater side -------------------------------

public class MyEvaluationDto
{
    public int AssignmentId { get; set; }
    public int CycleId { get; set; }
    public string CycleName { get; set; } = string.Empty;
    public DateTime EndDate { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string? EmployeeJobName { get; set; }
    public string? EmployeeImgUrl { get; set; }
    public EvalRaterType RaterType { get; set; }
    public EvalAssignmentStatus Status { get; set; }
    public DateTime? SubmittedAt { get; set; }
}

public class EvalFormQuestionDto
{
    public int QuestionId { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? TextAr { get; set; }
    public EvalQuestionType QuestionType { get; set; }
    public bool IsRequired { get; set; }
    public int? Score { get; set; }
    public string? Comment { get; set; }
}

public class EvalFormCompetencyDto
{
    public int CompetencyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Description { get; set; }
    public List<EvalFormQuestionDto> Questions { get; set; } = new();
}

public class EvalFormDto
{
    public int AssignmentId { get; set; }
    public string CycleName { get; set; } = string.Empty;
    public DateTime EndDate { get; set; }
    public int RatingScale { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string? EmployeeJobName { get; set; }
    public EvalRaterType RaterType { get; set; }
    public EvalAssignmentStatus Status { get; set; }
    public bool IsReadOnly { get; set; }
    public string? OverallComment { get; set; }
    public List<EvalFormCompetencyDto> Competencies { get; set; } = new();
}

public class EvalAnswerItemDto
{
    public int QuestionId { get; set; }
    public int? Score { get; set; }
    public string? Comment { get; set; }
}

public class SaveEvaluationDto
{
    public int AssignmentId { get; set; }
    public string? OverallComment { get; set; }

    /// <summary>false = save as draft, true = final submit (no more edits).</summary>
    public bool Submit { get; set; }

    public List<EvalAnswerItemDto> Answers { get; set; } = new();
}

// ------------------------------- Results / Reports -------------------------------

public class EvalGroupScoreDto
{
    /// <summary>Self / Manager / Peer / Subordinate / SecondLevelManager / Others.</summary>
    public string Group { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public int InvitedCount { get; set; }
    public int ResponsesCount { get; set; }

    /// <summary>Average on the rating scale (e.g. 1..5).</summary>
    public decimal? Average { get; set; }

    /// <summary>Average as a percentage of the scale.</summary>
    public decimal? Percent { get; set; }

    /// <summary>True when hidden from the employee to protect anonymity (still counted in the final score).</summary>
    public bool Hidden { get; set; }
}

public class EvalCompetencyScoreDto
{
    public int CompetencyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public decimal? SelfAverage { get; set; }
    public decimal? OthersAverage { get; set; }

    /// <summary>OthersAverage - SelfAverage (negative = employee over-rates himself = blind spot).</summary>
    public decimal? Gap { get; set; }

    /// <summary>Weighted score (percentage) for this competency.</summary>
    public decimal? WeightedPercent { get; set; }

    public Dictionary<string, decimal?> ByGroup { get; set; } = new();
}

public class EvalQuestionScoreDto
{
    public int QuestionId { get; set; }
    public string CompetencyName { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public string? TextAr { get; set; }
    public decimal? OthersAverage { get; set; }
    public decimal? SelfScore { get; set; }
    public int ResponsesCount { get; set; }
}

public class EvalCommentDto
{
    /// <summary>Rater group (empty when hidden for anonymity).</summary>
    public string? Group { get; set; }
    public string? Question { get; set; }
    public string Text { get; set; } = string.Empty;
}

public class EvalParticipantReportDto
{
    public int ParticipantId { get; set; }
    public int CycleId { get; set; }
    public string CycleName { get; set; } = string.Empty;
    public EvalCycleStatus CycleStatus { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string? EmployeeCode { get; set; }
    public string? JobName { get; set; }
    public string? TemplateName { get; set; }
    public int RatingScale { get; set; }

    /// <summary>True when the report is the anonymised employee view.</summary>
    public bool IsEmployeeView { get; set; }

    public decimal? FinalPercent { get; set; }
    public decimal? FinalOnScale { get; set; }
    public int InvitedCount { get; set; }
    public int ResponsesCount { get; set; }

    public List<EvalGroupScoreDto> Groups { get; set; } = new();
    public List<EvalCompetencyScoreDto> Competencies { get; set; } = new();
    public List<EvalQuestionScoreDto> Questions { get; set; } = new();
    public List<EvalQuestionScoreDto> Strengths { get; set; } = new();
    public List<EvalQuestionScoreDto> DevelopmentAreas { get; set; } = new();
    public List<EvalCommentDto> Comments { get; set; } = new();
}

public class MyEvalResultDto
{
    public int ParticipantId { get; set; }
    public int CycleId { get; set; }
    public string CycleName { get; set; } = string.Empty;
    public DateTime? PublishedAt { get; set; }
    public decimal? FinalScore { get; set; }
}

public class TeamEvalResultDto
{
    public int ParticipantId { get; set; }
    public int CycleId { get; set; }
    public string CycleName { get; set; } = string.Empty;
    public EvalCycleStatus CycleStatus { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string? JobName { get; set; }
    public EvalParticipantStatus Status { get; set; }
    public int TotalRaters { get; set; }
    public int SubmittedRaters { get; set; }
    public decimal? FinalScore { get; set; }
}
