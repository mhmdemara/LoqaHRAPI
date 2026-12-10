using System;
using System.Collections.Generic;
using LoqaHR.Access.Models.Talent;
using LoqaHR.Dtos.Performance;

namespace LoqaHR.Dtos.Talent
{
    // ====================================================================== talent reviews

    public class TalentReviewDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? DepartmentCode { get; set; }
        public int? GoalCycleId { get; set; }
        public string? GoalCycleName { get; set; }
        public int? EvalCycleId { get; set; }
        public string? EvalCycleName { get; set; }
        public decimal LowThreshold { get; set; }
        public decimal HighThreshold { get; set; }
        public TalentReviewStatus Status { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ClosedAt { get; set; }
        public int Employees { get; set; }
        public int ManagerDone { get; set; }
        public int Calibrated { get; set; }

        /// <summary>The caller's team in this review (manager view).</summary>
        public int MyTeam { get; set; }
        public int MyTeamDone { get; set; }
    }

    public class SaveTalentReviewDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? DepartmentCode { get; set; }
        public int? GoalCycleId { get; set; }
        public int? EvalCycleId { get; set; }
        public decimal LowThreshold { get; set; } = 60;
        public decimal HighThreshold { get; set; } = 85;
    }

    public class TalentReviewStatusDto
    {
        public int Id { get; set; }
        public TalentReviewStatus Status { get; set; }
    }

    public class TalentEntryDto
    {
        public int Id { get; set; }
        public PerfPersonDto Employee { get; set; } = new();
        public string? ManagerName { get; set; }
        public decimal? PerformanceScore { get; set; }

        /// <summary>From the score and the review thresholds.</summary>
        public TalentLevel? SuggestedPerformance { get; set; }
        public TalentLevel? ManagerPerformance { get; set; }
        public TalentLevel? ManagerPotential { get; set; }
        public string? ManagerNote { get; set; }
        public DateTime? ManagerSubmittedAt { get; set; }
        public TalentLevel? FinalPerformance { get; set; }
        public TalentLevel? FinalPotential { get; set; }
        public string? CalibrationNote { get; set; }
        public TalentLevel? RiskOfLoss { get; set; }
        public TalentLevel? ImpactOfLoss { get; set; }
        public bool IsKeyTalent { get; set; }

        /// <summary>1..9 = (potential − 1) × 3 + performance, from the final ratings or else the manager's.</summary>
        public int? Box { get; set; }
        public bool CanManagerEdit { get; set; }
        public bool CanCalibrate { get; set; }
    }

    public class ManagerInputDto
    {
        public int EntryId { get; set; }
        public TalentLevel Performance { get; set; }
        public TalentLevel Potential { get; set; }
        public TalentLevel? RiskOfLoss { get; set; }
        public TalentLevel? ImpactOfLoss { get; set; }
        public string? Note { get; set; }
    }

    public class CalibrateDto
    {
        public int EntryId { get; set; }
        public TalentLevel Performance { get; set; }
        public TalentLevel Potential { get; set; }
        public TalentLevel? RiskOfLoss { get; set; }
        public TalentLevel? ImpactOfLoss { get; set; }
        public bool IsKeyTalent { get; set; }
        public string? Note { get; set; }
    }

    /// <summary>A review with its entries (the caller's scope) and the count of each box.</summary>
    public class TalentGridDto
    {
        public TalentReviewDto Review { get; set; } = new();
        public List<TalentEntryDto> Entries { get; set; } = new();

        /// <summary>Index 1..9 (0 unused).</summary>
        public int[] BoxCounts { get; set; } = new int[10];
        public bool IsHr { get; set; }
    }

    /// <summary>Key talent: high box or flagged, from the latest closed review of each employee.</summary>
    public class KeyTalentDto
    {
        public PerfPersonDto Employee { get; set; } = new();
        public int ReviewId { get; set; }
        public string ReviewName { get; set; } = string.Empty;
        public DateTime? ReviewDate { get; set; }
        public int Box { get; set; }
        public TalentLevel? Performance { get; set; }
        public TalentLevel? Potential { get; set; }
        public TalentLevel? RiskOfLoss { get; set; }
        public TalentLevel? ImpactOfLoss { get; set; }
        public bool IsKeyTalent { get; set; }
        public List<string> SuccessorFor { get; set; } = new();
        public string? Note { get; set; }
    }

    // ====================================================================== succession

    public class SuccessorDto
    {
        public int Id { get; set; }
        public PerfPersonDto Employee { get; set; } = new();
        public SuccessorReadiness Readiness { get; set; }
        public SuccessorStatus Status { get; set; }
        public string? Notes { get; set; }
        public string? NominatedByName { get; set; }

        /// <summary>% of the position's required competency levels the employee reaches (null = no profile).</summary>
        public decimal? CompetencyFit { get; set; }

        /// <summary>Latest talent review box.</summary>
        public int? Box { get; set; }
        public bool CanRemove { get; set; }
    }

    public class CriticalPositionDto
    {
        public int Id { get; set; }
        public int JobPositionId { get; set; }
        public string JobTitle { get; set; } = string.Empty;
        public string? DepartmentName { get; set; }
        public int? IncumbentUserId { get; set; }
        public string? IncumbentName { get; set; }
        public PositionCriticality Criticality { get; set; }
        public TalentLevel VacancyRisk { get; set; }
        public string? Notes { get; set; }
        public bool IsActive { get; set; }
        public List<SuccessorDto> Successors { get; set; } = new();
        public int ReadyNow { get; set; }
        public int ReadySoon { get; set; }

        /// <summary>Covered = at least one approved successor ready now.</summary>
        public bool IsCovered { get; set; }
    }

    public class SaveCriticalPositionDto
    {
        public int Id { get; set; }
        public int JobPositionId { get; set; }
        public int? IncumbentUserId { get; set; }
        public PositionCriticality Criticality { get; set; } = PositionCriticality.High;
        public TalentLevel VacancyRisk { get; set; } = TalentLevel.Medium;
        public string? Notes { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class NominateDto
    {
        public int PositionId { get; set; }
        public int UserId { get; set; }
        public SuccessorReadiness Readiness { get; set; }
        public string? Notes { get; set; }
    }

    public class SuccessionSummaryDto
    {
        public int Positions { get; set; }
        public int Covered { get; set; }

        /// <summary>% of active critical positions with a ready-now approved successor.</summary>
        public decimal Coverage { get; set; }
        public int WithoutSuccessor { get; set; }
        public int ProposedToApprove { get; set; }
        public List<CriticalPositionDto> Items { get; set; } = new();
    }

    /// <summary>Suggested successor: employee with a high box and / or a good competency fit.</summary>
    public class SuccessorSuggestionDto
    {
        public PerfPersonDto Employee { get; set; } = new();
        public int? Box { get; set; }
        public decimal? CompetencyFit { get; set; }
    }

    // ====================================================================== career paths

    public class CareerPathDto
    {
        public int Id { get; set; }
        public int FromJobPositionId { get; set; }
        public string FromTitle { get; set; } = string.Empty;
        public int ToJobPositionId { get; set; }
        public string ToTitle { get; set; } = string.Empty;
        public CareerMoveType MoveType { get; set; }
        public decimal? TypicalYears { get; set; }
        public string? Notes { get; set; }
    }

    public class SaveCareerPathDto
    {
        public int Id { get; set; }
        public int FromJobPositionId { get; set; }
        public int ToJobPositionId { get; set; }
        public CareerMoveType MoveType { get; set; }
        public decimal? TypicalYears { get; set; }
        public string? Notes { get; set; }
    }

    /// <summary>A next job of the employee with his competency gap to it.</summary>
    public class NextJobDto
    {
        public CareerPathDto Path { get; set; } = new();
        public List<CompetencyGapDto> Gaps { get; set; } = new();
        public decimal? Fit { get; set; }

        /// <summary>Open internal openings for this job.</summary>
        public int OpenOpenings { get; set; }
    }

    public class MyCareerDto
    {
        public PerfPersonDto Employee { get; set; } = new();
        public int? JobPositionId { get; set; }
        public string? JobTitle { get; set; }
        public List<NextJobDto> NextJobs { get; set; } = new();
        public int? LatestBox { get; set; }
        public List<string> SuccessorFor { get; set; } = new();
    }

    // ====================================================================== internal opportunities

    public class InternalOpeningDto
    {
        public int Id { get; set; }
        public string ReferenceNumber { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? TitleAr { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string? WorkLocation { get; set; }
        public string? Description { get; set; }
        public string? Requirements { get; set; }
        public int? MinExperienceYears { get; set; }
        public DateTime? CloseDate { get; set; }

        /// <summary>The opening's job is a next step of my career path.</summary>
        public bool MatchesMyPath { get; set; }
        public string? MyApplicationNumber { get; set; }
        public string? MyStatus { get; set; }
    }

    public class InternalApplyDto
    {
        public int OpeningId { get; set; }
        public string? CoverLetter { get; set; }
    }

    public class MyInternalApplicationDto
    {
        public int Id { get; set; }
        public string ApplicationNumber { get; set; } = string.Empty;
        public string JobTitle { get; set; } = string.Empty;
        public string ReferenceNumber { get; set; } = string.Empty;
        public DateTime AppliedAt { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
