using System;
using System.Collections.Generic;

namespace LoqaHR.Dtos.Ai
{
    public class AiStatusDto
    {
        public bool Ready { get; set; }
        public bool Enabled { get; set; }
        public string Provider { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;

        /// <summary>disabled, apiKey, model, azureEndpoint, azureDeployment</summary>
        public List<string> Problems { get; set; } = new();
        public bool MaskContacts { get; set; }
        public int MonthlyLimit { get; set; }
        public int UsedThisMonth { get; set; }
        public bool CanManage { get; set; }
    }

    // ------------------------------------------------------------------ screening

    public class AiRequirementDto
    {
        public string Requirement { get; set; } = string.Empty;

        /// <summary>Yes, Partly, No, Unknown</summary>
        public string Met { get; set; } = "Unknown";
        public string? Evidence { get; set; }
    }

    public class AiProfileDto
    {
        public string? CurrentTitle { get; set; }
        public decimal? TotalYears { get; set; }
        public string? Education { get; set; }
        public List<string> Skills { get; set; } = new();
        public List<string> Languages { get; set; } = new();
        public List<string> Certifications { get; set; } = new();
    }

    public class AiScreeningDetailsDto
    {
        public List<string> Strengths { get; set; } = new();
        public List<string> Gaps { get; set; } = new();
        public List<AiRequirementDto> Requirements { get; set; } = new();
        public AiProfileDto Profile { get; set; } = new();
        public List<string> ToVerify { get; set; } = new();
    }

    public class AiScreeningDto
    {
        public int Id { get; set; }
        public int ApplicationId { get; set; }
        public string? ApplicationNumber { get; set; }
        public int CandidateId { get; set; }
        public string CandidateName { get; set; } = string.Empty;
        public string? CurrentTitle { get; set; }
        public string Stage { get; set; } = string.Empty;
        public DateTime AppliedAt { get; set; }

        /// <summary>Done, Failed, or "None" (application not screened yet).</summary>
        public string Status { get; set; } = "None";
        public int Score { get; set; }
        public string? Recommendation { get; set; }
        public string? Summary { get; set; }
        public AiScreeningDetailsDto? Details { get; set; }
        public bool UsedCv { get; set; }
        public string? Language { get; set; }
        public string? Model { get; set; }
        public string? Error { get; set; }
        public DateTime? ScreenedAt { get; set; }
        public string? ScreenedByName { get; set; }

        /// <summary>The human screening score (screening template), when there is one.</summary>
        public decimal? HumanScore { get; set; }
    }

    public class AiOpeningScreeningsDto
    {
        public int OpeningId { get; set; }
        public string OpeningTitle { get; set; } = string.Empty;
        public int Applications { get; set; }
        public int Screened { get; set; }
        public bool CanManage { get; set; }
        public List<AiScreeningDto> Items { get; set; } = new();
    }

    public class AiScreenDto
    {
        public int ApplicationId { get; set; }
        public string Language { get; set; } = "ar";
    }

    public class AiScreenOpeningDto
    {
        public int OpeningId { get; set; }
        public string Language { get; set; } = "ar";

        /// <summary>Only applications without a successful screening (default) or all active ones.</summary>
        public bool OnlyNew { get; set; } = true;
    }

    // ------------------------------------------------------------------ job description

    public class AiJobDescriptionRequestDto
    {
        public string Title { get; set; } = string.Empty;
        public string? Department { get; set; }
        public string? Level { get; set; }
        public string? EmploymentType { get; set; }
        public string? Location { get; set; }
        public int? MinExperienceYears { get; set; }

        /// <summary>Free notes: main tasks, must-have skills, tools…</summary>
        public string? KeyPoints { get; set; }
        public string Language { get; set; } = "ar";

        /// <summary>Optional: the opening it is written for (its current text is used as a base).</summary>
        public int? OpeningId { get; set; }
    }

    public class AiJobDescriptionDto
    {
        public string Title { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public List<string> Responsibilities { get; set; } = new();
        public List<string> Requirements { get; set; } = new();
        public List<string> Preferred { get; set; } = new();
        public List<string> Benefits { get; set; } = new();

        /// <summary>The whole description as plain text (for the opening's description field).</summary>
        public string DescriptionText { get; set; } = string.Empty;
        public string RequirementsText { get; set; } = string.Empty;
    }

    public class AiApplyJobDescriptionDto
    {
        public int OutputId { get; set; }
        public int OpeningId { get; set; }
    }

    // ------------------------------------------------------------------ interview questions and summary

    public class AiQuestionsRequestDto
    {
        public int ApplicationId { get; set; }
        public int Count { get; set; } = 8;

        /// <summary>Technical, Behavioral, Situational, Culture, Gaps</summary>
        public List<string> Focus { get; set; } = new();
        public string Language { get; set; } = "ar";
    }

    public class AiQuestionDto
    {
        public string Category { get; set; } = string.Empty;
        public string Question { get; set; } = string.Empty;
        public string? Purpose { get; set; }
        public string? GoodAnswer { get; set; }
        public string? FollowUp { get; set; }
    }

    public class AiQuestionsDto
    {
        public List<AiQuestionDto> Questions { get; set; } = new();
    }

    public class AiSummaryRequestDto
    {
        public int ApplicationId { get; set; }
        public string Language { get; set; } = "ar";
    }

    public class AiManagerSummaryDto
    {
        public string Headline { get; set; } = string.Empty;
        public string Fit { get; set; } = string.Empty;
        public List<string> Strengths { get; set; } = new();
        public List<string> Concerns { get; set; } = new();
        public List<string> InterviewInsights { get; set; } = new();
        public string? SuggestedNextStep { get; set; }
    }

    /// <summary>A kept AI output (job description, questions or summary).</summary>
    public class AiOutputDto
    {
        public int Id { get; set; }
        public string Feature { get; set; } = string.Empty;
        public int? ApplicationId { get; set; }
        public int? OpeningId { get; set; }
        public string Language { get; set; } = "ar";
        public object? Content { get; set; }
        public string? Model { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? CreatedByName { get; set; }
    }

    public class AiUsageRowDto
    {
        public DateTime At { get; set; }
        public string Feature { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
        public string Model { get; set; } = string.Empty;
        public int InputTokens { get; set; }
        public int OutputTokens { get; set; }
        public int DurationMs { get; set; }
        public bool Succeeded { get; set; }
        public string? Error { get; set; }
        public string? UserName { get; set; }
    }

    public class AiUsageDto
    {
        public string Month { get; set; } = string.Empty;
        public int Requests { get; set; }
        public int Failed { get; set; }
        public long InputTokens { get; set; }
        public long OutputTokens { get; set; }
        public Dictionary<string, int> ByFeature { get; set; } = new();
        public List<AiUsageRowDto> Recent { get; set; } = new();
    }
}
