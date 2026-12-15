using System.ComponentModel.DataAnnotations;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.Recruitment;

// =====================================================================================
//  Phase 3: AI recruitment assistant — CV screening, job descriptions, interview questions and
//  summaries for the hiring manager, with the company's own AI provider (settings group "ai").
//  The AI only advises: people move the applications through the stages.
// =====================================================================================

public enum AiScreeningStatus
{
    Done = 0,
    Failed = 1,
}

public enum AiRecommendation
{
    NoMatch = 0,
    Partial = 1,
    Match = 2,
    StrongMatch = 3,
}

public enum AiFeature
{
    Screening = 0,
    JobDescription = 1,
    InterviewQuestions = 2,
    ManagerSummary = 3,
    TestConnection = 9,
}

/// <summary>An AI screening of an application against its job opening (the latest one counts).</summary>
public class AiScreeningModel : BaseModel
{
    public int ApplicationId { get; set; }
    public virtual JobApplicationModel? Application { get; set; }
    public int JobOpeningId { get; set; }

    public AiScreeningStatus Status { get; set; }

    /// <summary>0..100</summary>
    public int Score { get; set; }
    public AiRecommendation Recommendation { get; set; }

    [MaxLength(2000)]
    public string? Summary { get; set; }

    /// <summary>JSON: strengths, gaps, requirements (met / partly / no + evidence), extracted profile, points to verify.</summary>
    public string? DetailsJson { get; set; }

    /// <summary>The CV file that was read (null: the profile only).</summary>
    public int? CvFileId { get; set; }

    [MaxLength(5)]
    public string Language { get; set; } = "ar";

    [MaxLength(30)]
    public string Provider { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Model { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Error { get; set; }
}

/// <summary>Other AI outputs kept to be read again without a new request: job descriptions, interview questions, summaries.</summary>
public class AiOutputModel : BaseModel
{
    public AiFeature Feature { get; set; }
    public int? ApplicationId { get; set; }
    public int? JobOpeningId { get; set; }

    [MaxLength(5)]
    public string Language { get; set; } = "ar";

    /// <summary>The request (title, focus…) as JSON.</summary>
    public string? InputJson { get; set; }

    public string ContentJson { get; set; } = "{}";

    [MaxLength(100)]
    public string Model { get; set; } = string.Empty;
}

/// <summary>One call to the AI provider (cost control and audit; no CV text is kept).</summary>
public class AiUsageModel : BaseModel
{
    public AiFeature Feature { get; set; }
    public int? EntityId { get; set; }

    [MaxLength(30)]
    public string Provider { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Model { get; set; } = string.Empty;

    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
    public int DurationMs { get; set; }
    public bool Succeeded { get; set; }

    [MaxLength(500)]
    public string? Error { get; set; }
}
