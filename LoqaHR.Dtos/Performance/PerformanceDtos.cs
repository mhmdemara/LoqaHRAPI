using System;
using System.Collections.Generic;
using LoqaHR.Access.Models.Performance;

namespace LoqaHR.Dtos.Performance
{
    /// <summary>Employee shown on a performance screen.</summary>
    public class PerfPersonDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Code { get; set; }
        public string? JobName { get; set; }
        public string? DepartmentCode { get; set; }
    }

    // ====================================================================== competency framework

    public class CompetencyLevelDto
    {
        public int Level { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class CompetencyDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? NameAr { get; set; }
        public string? Description { get; set; }
        public bool IsActive { get; set; }
        public List<CompetencyLevelDto> Levels { get; set; } = new();
        public int JobsCount { get; set; }
    }

    public class SaveCompetencyLevelsDto
    {
        public int CompetencyId { get; set; }

        /// <summary>Levels 1..5 (missing levels are removed).</summary>
        public List<CompetencyLevelDto> Levels { get; set; } = new();
    }

    public class JobCompetencyDto
    {
        public int CompetencyId { get; set; }
        public string? CompetencyName { get; set; }
        public int RequiredLevel { get; set; }
    }

    public class JobProfileDto
    {
        public int JobPositionId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Code { get; set; }
        public string? DepartmentName { get; set; }
        public List<JobCompetencyDto> Competencies { get; set; } = new();
    }

    public class SaveJobCompetenciesDto
    {
        public int JobPositionId { get; set; }
        public List<JobCompetencyDto> Competencies { get; set; } = new();
    }

    /// <summary>Required vs current level of one competency for one employee.</summary>
    public class CompetencyGapDto
    {
        public int CompetencyId { get; set; }
        public string CompetencyName { get; set; } = string.Empty;
        public int? RequiredLevel { get; set; }
        public int? CurrentLevel { get; set; }

        /// <summary>RequiredLevel − CurrentLevel when both are known and positive.</summary>
        public int Gap { get; set; }
        public string? Note { get; set; }
        public DateTime? AssessedAt { get; set; }
    }

    public class EmployeeCompetenciesDto
    {
        public PerfPersonDto Employee { get; set; } = new();
        public int? JobPositionId { get; set; }
        public string? JobTitle { get; set; }
        public List<CompetencyGapDto> Competencies { get; set; } = new();
        public bool CanAssess { get; set; }
    }

    public class AssessCompetencyDto
    {
        public int UserId { get; set; }
        public int CompetencyId { get; set; }

        /// <summary>1..5; null removes the assessment.</summary>
        public int? Level { get; set; }
        public string? Note { get; set; }
    }

    // ====================================================================== goals

    public class GoalCycleDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public DateTime? PlanningDeadline { get; set; }
        public DateTime? MidReviewDate { get; set; }
        public GoalCycleStatus Status { get; set; }
        public int MinGoals { get; set; }
        public int MaxGoals { get; set; }
        public int RatingScale { get; set; }
        public int PlansCount { get; set; }
        public int ApprovedCount { get; set; }
        public int RatedCount { get; set; }
    }

    public class SaveGoalCycleDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }
        public string? PlanningDeadline { get; set; }
        public string? MidReviewDate { get; set; }
        public int MinGoals { get; set; } = 3;
        public int MaxGoals { get; set; } = 8;
        public int RatingScale { get; set; } = 5;
    }

    public class GoalCycleStatusDto
    {
        public int Id { get; set; }
        public GoalCycleStatus Status { get; set; }
    }

    public class GoalUpdateDto
    {
        public int Id { get; set; }
        public decimal? Value { get; set; }
        public int Progress { get; set; }
        public string? Note { get; set; }
        public string? ByName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class GoalDto
    {
        public int Id { get; set; }
        public int CycleId { get; set; }
        public GoalLevel Level { get; set; }
        public int? PlanId { get; set; }
        public string? DepartmentCode { get; set; }
        public int? ParentGoalId { get; set; }
        public string? ParentGoalTitle { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public GoalMeasureType MeasureType { get; set; }
        public decimal? StartValue { get; set; }
        public decimal? TargetValue { get; set; }
        public decimal? CurrentValue { get; set; }
        public string? Unit { get; set; }
        public decimal Weight { get; set; }
        public DateTime? DueDate { get; set; }
        public int Progress { get; set; }
        public GoalStatus Status { get; set; }
        public int? SelfRating { get; set; }
        public string? SelfComment { get; set; }
        public int? ManagerRating { get; set; }
        public string? ManagerComment { get; set; }

        /// <summary>Individual goals linked to this company / department goal.</summary>
        public int AlignedCount { get; set; }
        public List<GoalUpdateDto> Updates { get; set; } = new();
    }

    public class SaveGoalDto
    {
        public int Id { get; set; }
        public int CycleId { get; set; }
        public GoalLevel Level { get; set; }

        /// <summary>Individual goal of another employee (manager / HR); null = my own plan.</summary>
        public int? UserId { get; set; }
        public string? DepartmentCode { get; set; }
        public int? ParentGoalId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public GoalMeasureType MeasureType { get; set; }
        public decimal? StartValue { get; set; }
        public decimal? TargetValue { get; set; }
        public string? Unit { get; set; }
        public decimal Weight { get; set; }
        public string? DueDate { get; set; }
    }

    public class GoalProgressDto
    {
        public int GoalId { get; set; }

        /// <summary>Number / currency / percent goals: the current value (progress is computed).</summary>
        public decimal? Value { get; set; }

        /// <summary>Milestone goals (or no target): 0..100.</summary>
        public int? Progress { get; set; }
        public string? Note { get; set; }

        /// <summary>Mark the goal completed / cancelled.</summary>
        public GoalStatus? Status { get; set; }
    }

    public class GoalPlanDto
    {
        public int Id { get; set; }
        public int CycleId { get; set; }
        public string? CycleName { get; set; }
        public GoalCycleStatus CycleStatus { get; set; }
        public int RatingScale { get; set; }
        public int MinGoals { get; set; }
        public int MaxGoals { get; set; }
        public PerfPersonDto Employee { get; set; } = new();
        public string? ManagerName { get; set; }
        public GoalPlanStatus Status { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? ReturnNote { get; set; }
        public DateTime? MidReviewAt { get; set; }
        public string? MidReviewNote { get; set; }
        public DateTime? SelfRatedAt { get; set; }
        public DateTime? RatedAt { get; set; }
        public string? ManagerSummary { get; set; }
        public decimal? FinalScore { get; set; }
        public decimal TotalWeight { get; set; }

        /// <summary>Weighted progress of the active goals (0..100).</summary>
        public decimal OverallProgress { get; set; }
        public int GoalsCount { get; set; }
        public List<GoalDto> Goals { get; set; } = new();

        // what the caller can do
        public bool IsMine { get; set; }
        public bool CanEditGoals { get; set; }
        public bool CanSubmit { get; set; }
        public bool CanApprove { get; set; }
        public bool CanUpdateProgress { get; set; }
        public bool CanMidReview { get; set; }
        public bool CanSelfRate { get; set; }
        public bool CanRate { get; set; }
    }

    public class GoalPlanDecisionDto
    {
        public int PlanId { get; set; }
        public bool Approve { get; set; }
        public string? Note { get; set; }
    }

    public class MidReviewDto
    {
        public int PlanId { get; set; }
        public string? Note { get; set; }
    }

    public class GoalRatingDto
    {
        public int GoalId { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
    }

    public class RatePlanDto
    {
        public int PlanId { get; set; }
        public List<GoalRatingDto> Ratings { get; set; } = new();

        /// <summary>Manager rating: overall comment.</summary>
        public string? Summary { get; set; }
    }

    // ====================================================================== check-ins

    public class CheckInDto
    {
        public int Id { get; set; }
        public PerfPersonDto Employee { get; set; } = new();
        public string? ManagerName { get; set; }
        public DateTime MeetingDate { get; set; }
        public int? GoalId { get; set; }
        public string? GoalTitle { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string? ActionItems { get; set; }
        public string? EmployeeComment { get; set; }
        public DateTime? AcknowledgedAt { get; set; }
        public bool IsMine { get; set; }
        public bool CanEdit { get; set; }
    }

    public class SaveCheckInDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string? MeetingDate { get; set; }
        public int? GoalId { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string? ActionItems { get; set; }
    }

    public class AcknowledgeDto
    {
        public int Id { get; set; }
        public string? Comment { get; set; }
    }

    // ====================================================================== PIP

    public class PipObjectiveDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? SuccessCriteria { get; set; }
        public DateTime? DueDate { get; set; }
        public PipObjectiveStatus Status { get; set; }
        public string? Comment { get; set; }
    }

    public class PipReviewDto
    {
        public int Id { get; set; }
        public DateTime ReviewDate { get; set; }
        public PipReviewRating Rating { get; set; }
        public string Notes { get; set; } = string.Empty;
        public string? ByName { get; set; }
    }

    public class PipDto
    {
        public int Id { get; set; }
        public PerfPersonDto Employee { get; set; } = new();
        public int ManagerId { get; set; }
        public string? ManagerName { get; set; }
        public PipSource Source { get; set; }
        public int? SourceId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? Support { get; set; }
        public DateTime StartDate { get; set; }
        public int DurationDays { get; set; }
        public DateTime EndDate { get; set; }
        public int DaysLeft { get; set; }
        public PipStatus Status { get; set; }
        public DateTime? AcknowledgedAt { get; set; }
        public string? EmployeeComment { get; set; }
        public string? OutcomeNote { get; set; }
        public DateTime? ClosedAt { get; set; }
        public int ObjectivesMet { get; set; }
        public int ObjectivesCount { get; set; }
        public PipReviewRating? LastRating { get; set; }
        public List<PipObjectiveDto> Objectives { get; set; } = new();
        public List<PipReviewDto> Reviews { get; set; } = new();
        public bool IsMine { get; set; }
        public bool CanManage { get; set; }
    }

    public class SavePipDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public PipSource Source { get; set; }
        public int? SourceId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string? Support { get; set; }
        public string? StartDate { get; set; }

        /// <summary>30, 60 or 90</summary>
        public int DurationDays { get; set; } = 60;
        public List<PipObjectiveDto> Objectives { get; set; } = new();
    }

    public class PipReviewInputDto
    {
        public int PipId { get; set; }
        public string? ReviewDate { get; set; }
        public PipReviewRating Rating { get; set; }
        public string Notes { get; set; } = string.Empty;

        /// <summary>Objective statuses at this review (optional).</summary>
        public List<PipObjectiveDto>? Objectives { get; set; }
    }

    public class ClosePipDto
    {
        public int PipId { get; set; }

        /// <summary>Succeeded, Failed, Extended or Cancelled.</summary>
        public PipStatus Outcome { get; set; }

        /// <summary>Extended: 30, 60 or 90 more days.</summary>
        public int? ExtendDays { get; set; }
        public string? Note { get; set; }
    }

    /// <summary>Employee with a low score and no open PIP.</summary>
    public class PipCandidateDto
    {
        public PerfPersonDto Employee { get; set; } = new();
        public PipSource Source { get; set; }
        public int SourceId { get; set; }
        public string SourceName { get; set; } = string.Empty;
        public decimal Score { get; set; }
    }

    // ====================================================================== IDP

    public class IdpItemDto
    {
        public int Id { get; set; }
        public int? CompetencyId { get; set; }
        public string? CompetencyName { get; set; }
        public int? CurrentLevel { get; set; }
        public int? TargetLevel { get; set; }
        public IdpActivityType ActivityType { get; set; }

        /// <summary>Course activity: the catalog course.</summary>
        public int? CourseId { get; set; }
        public string? CourseTitle { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int? MentorId { get; set; }
        public string? MentorName { get; set; }
        public DateTime? DueDate { get; set; }
        public IdpItemStatus Status { get; set; }
        public int Progress { get; set; }
        public string? Note { get; set; }
        public DateTime? CompletedAt { get; set; }
    }

    public class IdpDto
    {
        public int Id { get; set; }
        public PerfPersonDto Employee { get; set; } = new();
        public string? ManagerName { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string? CareerAspiration { get; set; }
        public int? TargetJobPositionId { get; set; }
        public string? TargetJobTitle { get; set; }
        public IdpStatus Status { get; set; }
        public DateTime? SubmittedAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public string? ReturnNote { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int Progress { get; set; }
        public int ItemsDone { get; set; }
        public int ItemsCount { get; set; }
        public List<IdpItemDto> Items { get; set; } = new();
        public bool IsMine { get; set; }
        public bool CanEdit { get; set; }
        public bool CanSubmit { get; set; }
        public bool CanApprove { get; set; }
        public bool CanUpdateItems { get; set; }
    }

    public class SaveIdpDto
    {
        public int Id { get; set; }

        /// <summary>Manager / HR making a plan for an employee; null = my own.</summary>
        public int? UserId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }
        public string? CareerAspiration { get; set; }
        public int? TargetJobPositionId { get; set; }
        public List<IdpItemDto> Items { get; set; } = new();
    }

    public class IdpDecisionDto
    {
        public int IdpId { get; set; }
        public bool Approve { get; set; }
        public string? Note { get; set; }
    }

    public class IdpItemProgressDto
    {
        public int ItemId { get; set; }
        public IdpItemStatus Status { get; set; }
        public int Progress { get; set; }
        public string? Note { get; set; }
    }

    // ====================================================================== dashboard

    /// <summary>Performance summary of the manager's team (or all employees for HR).</summary>
    public class PerformanceSummaryDto
    {
        public int? CycleId { get; set; }
        public string? CycleName { get; set; }
        public GoalCycleStatus? CycleStatus { get; set; }
        public int Employees { get; set; }
        public int PlansDraft { get; set; }
        public int PlansSubmitted { get; set; }
        public int PlansApproved { get; set; }
        public int PlansRated { get; set; }
        public decimal? AverageProgress { get; set; }
        public decimal? AverageScore { get; set; }
        public int ActivePips { get; set; }
        public int IdpsPendingApproval { get; set; }
        public int ActiveIdps { get; set; }
        public int CheckInsLast30Days { get; set; }
        public List<GoalPlanDto> Plans { get; set; } = new();
    }
}
