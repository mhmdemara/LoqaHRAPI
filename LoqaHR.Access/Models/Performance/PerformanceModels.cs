using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.Evaluation360;
using LoqaHR.Access.Models.Organization;

namespace LoqaHR.Access.Models.Performance
{
    // =====================================================================================
    //  Phase 2 / module 1: competency framework, goals (cycles, plans, progress, check-ins),
    //  performance improvement plans (PIP) and individual development plans (IDP).
    //  Competencies are the 360 evaluation competencies (EvalCompetencyModel) with levels.
    // =====================================================================================

    // ------------------------------------------------------------------ competency framework

    /// <summary>Proficiency level of a competency (1 = basic … 5 = expert) with what it looks like.</summary>
    public class CompetencyLevelModel : BaseModel
    {
        public int CompetencyId { get; set; }
        public EvalCompetencyModel? Competency { get; set; }

        /// <summary>1..5</summary>
        public int Level { get; set; }

        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }
    }

    /// <summary>Level of a competency a job position needs.</summary>
    public class JobCompetencyModel : BaseModel
    {
        public int JobPositionId { get; set; }
        public JobPositionModel? JobPosition { get; set; }

        public int CompetencyId { get; set; }
        public EvalCompetencyModel? Competency { get; set; }

        /// <summary>1..5</summary>
        public int RequiredLevel { get; set; }
    }

    /// <summary>Current level of an employee in a competency (set by the manager or HR).</summary>
    public class EmployeeCompetencyModel : BaseModel
    {
        public int UserId { get; set; }
        public AppUser? User { get; set; }

        public int CompetencyId { get; set; }
        public EvalCompetencyModel? Competency { get; set; }

        /// <summary>1..5</summary>
        public int Level { get; set; }

        [MaxLength(500)]
        public string? Note { get; set; }

        public int AssessedBy { get; set; }
        public DateTime AssessedAt { get; set; }
    }

    // ------------------------------------------------------------------ goals

    public enum GoalCycleStatus
    {
        Draft = 0,
        /// <summary>Employees write their goals and send them to the manager.</summary>
        Planning = 1,
        /// <summary>Goals approved; progress is tracked.</summary>
        InProgress = 2,
        /// <summary>Self and manager ratings at the end of the cycle.</summary>
        Review = 3,
        Closed = 4,
    }

    public enum GoalLevel
    {
        Company = 0,
        Department = 1,
        Individual = 2,
    }

    public enum GoalMeasureType
    {
        /// <summary>0..100 %</summary>
        Percent = 0,
        Number = 1,
        Currency = 2,
        /// <summary>Done / not done.</summary>
        Milestone = 3,
    }

    public enum GoalStatus
    {
        Active = 0,
        Completed = 1,
        Cancelled = 2,
    }

    public enum GoalPlanStatus
    {
        Draft = 0,
        Submitted = 1,
        Approved = 2,
        /// <summary>Sent back to the employee with a note.</summary>
        Returned = 3,
        /// <summary>Self rating done, waiting for the manager.</summary>
        SelfRated = 4,
        /// <summary>Manager rating done; the final score is set.</summary>
        Rated = 5,
    }

    /// <summary>A goal period (usually a year) with its dates and rules.</summary>
    public class GoalCycleModel : BaseModel
    {
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        /// <summary>Employees send their goals before this date.</summary>
        public DateTime? PlanningDeadline { get; set; }

        /// <summary>Mid-cycle review date (reminder).</summary>
        public DateTime? MidReviewDate { get; set; }

        public GoalCycleStatus Status { get; set; } = GoalCycleStatus.Draft;

        public int MinGoals { get; set; } = 3;
        public int MaxGoals { get; set; } = 8;

        /// <summary>Rating 1..RatingScale per goal at the end of the cycle.</summary>
        public int RatingScale { get; set; } = 5;
    }

    /// <summary>
    /// A goal. Company and department goals are set by HR; individual goals belong to an employee's plan,
    /// carry a weight (the plan's weights total 100) and can align to a company or department goal.
    /// </summary>
    public class GoalModel : BaseModel
    {
        public int CycleId { get; set; }
        public GoalCycleModel? Cycle { get; set; }

        public GoalLevel Level { get; set; }

        /// <summary>Individual goals: the employee's plan.</summary>
        public int? PlanId { get; set; }
        public GoalPlanModel? Plan { get; set; }

        /// <summary>Department goals: the department code.</summary>
        [MaxLength(50)]
        public string? DepartmentCode { get; set; }

        /// <summary>Company / department goal this goal supports.</summary>
        public int? ParentGoalId { get; set; }
        public GoalModel? ParentGoal { get; set; }

        [Required, MaxLength(250)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? Description { get; set; }

        public GoalMeasureType MeasureType { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? StartValue { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? TargetValue { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? CurrentValue { get; set; }

        [MaxLength(30)]
        public string? Unit { get; set; }

        /// <summary>Individual goals: % of the plan (the plan's goals total 100).</summary>
        [Column(TypeName = "decimal(5,2)")]
        public decimal Weight { get; set; }

        public DateTime? DueDate { get; set; }

        /// <summary>0..100, from the current value or set by hand.</summary>
        public int Progress { get; set; }

        public GoalStatus Status { get; set; } = GoalStatus.Active;

        public int? SelfRating { get; set; }

        [MaxLength(1000)]
        public string? SelfComment { get; set; }

        public int? ManagerRating { get; set; }

        [MaxLength(1000)]
        public string? ManagerComment { get; set; }

        public List<GoalUpdateModel> Updates { get; set; } = new();
    }

    /// <summary>The goals of one employee for one cycle, approved by the manager and rated at the end.</summary>
    public class GoalPlanModel : BaseModel
    {
        public int CycleId { get; set; }
        public GoalCycleModel? Cycle { get; set; }

        public int UserId { get; set; }
        public AppUser? User { get; set; }

        /// <summary>Manager when the plan was made (direct manager).</summary>
        public int? ManagerId { get; set; }

        public GoalPlanStatus Status { get; set; } = GoalPlanStatus.Draft;

        public DateTime? SubmittedAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public int? ApprovedBy { get; set; }

        [MaxLength(1000)]
        public string? ReturnNote { get; set; }

        public DateTime? MidReviewAt { get; set; }

        [MaxLength(2000)]
        public string? MidReviewNote { get; set; }

        public DateTime? SelfRatedAt { get; set; }
        public DateTime? RatedAt { get; set; }
        public int? RatedBy { get; set; }

        [MaxLength(2000)]
        public string? ManagerSummary { get; set; }

        /// <summary>0..100: weighted manager ratings.</summary>
        [Column(TypeName = "decimal(5,2)")]
        public decimal? FinalScore { get; set; }

        public List<GoalModel> Goals { get; set; } = new();
    }

    /// <summary>Progress update / note on a goal.</summary>
    public class GoalUpdateModel : BaseModel
    {
        public int GoalId { get; set; }
        public GoalModel? Goal { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal? Value { get; set; }

        public int Progress { get; set; }

        [MaxLength(1000)]
        public string? Note { get; set; }

        public int ByUserId { get; set; }
    }

    /// <summary>One-to-one meeting between a manager and an employee (continuous feedback).</summary>
    public class CheckInModel : BaseModel
    {
        public int UserId { get; set; }
        public AppUser? User { get; set; }

        public int ManagerId { get; set; }

        public DateTime MeetingDate { get; set; }

        /// <summary>Goal discussed (optional).</summary>
        public int? GoalId { get; set; }
        public GoalModel? Goal { get; set; }

        [Required, MaxLength(3000)]
        public string Summary { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string? ActionItems { get; set; }

        /// <summary>Employee's own comment on the meeting.</summary>
        [MaxLength(2000)]
        public string? EmployeeComment { get; set; }

        public DateTime? AcknowledgedAt { get; set; }
    }

    // ------------------------------------------------------------------ PIP

    public enum PipStatus
    {
        Draft = 0,
        Active = 1,
        Extended = 2,
        Succeeded = 3,
        Failed = 4,
        Cancelled = 5,
    }

    public enum PipSource
    {
        Manual = 0,
        /// <summary>Low final score of a goal plan.</summary>
        Goals = 1,
        /// <summary>Low final score of a 360 evaluation.</summary>
        Evaluation = 2,
    }

    public enum PipObjectiveStatus
    {
        Open = 0,
        Met = 1,
        NotMet = 2,
    }

    public enum PipReviewRating
    {
        OnTrack = 0,
        AtRisk = 1,
        OffTrack = 2,
    }

    /// <summary>Performance improvement plan: 30, 60 or 90 days of improvement objectives and follow-ups.</summary>
    public class PipModel : BaseModel
    {
        public int UserId { get; set; }
        public AppUser? User { get; set; }

        public int ManagerId { get; set; }

        public PipSource Source { get; set; }

        /// <summary>Goal plan or 360 participant the PIP came from.</summary>
        public int? SourceId { get; set; }

        [Required, MaxLength(2000)]
        public string Reason { get; set; } = string.Empty;

        /// <summary>Help the company gives (training, coaching…).</summary>
        [MaxLength(2000)]
        public string? Support { get; set; }

        public DateTime StartDate { get; set; }

        /// <summary>30, 60 or 90</summary>
        public int DurationDays { get; set; }

        public DateTime EndDate { get; set; }

        public PipStatus Status { get; set; } = PipStatus.Draft;

        public DateTime? AcknowledgedAt { get; set; }

        [MaxLength(2000)]
        public string? EmployeeComment { get; set; }

        [MaxLength(2000)]
        public string? OutcomeNote { get; set; }

        public DateTime? ClosedAt { get; set; }
        public int? ClosedBy { get; set; }

        public List<PipObjectiveModel> Objectives { get; set; } = new();
        public List<PipReviewModel> Reviews { get; set; } = new();
    }

    public class PipObjectiveModel : BaseModel
    {
        public int PipId { get; set; }
        public PipModel? Pip { get; set; }

        [Required, MaxLength(250)]
        public string Title { get; set; } = string.Empty;

        /// <summary>How success is measured.</summary>
        [MaxLength(1000)]
        public string? SuccessCriteria { get; set; }

        public DateTime? DueDate { get; set; }

        public PipObjectiveStatus Status { get; set; } = PipObjectiveStatus.Open;

        [MaxLength(1000)]
        public string? Comment { get; set; }

        public int SortOrder { get; set; }
    }

    public class PipReviewModel : BaseModel
    {
        public int PipId { get; set; }
        public PipModel? Pip { get; set; }

        public DateTime ReviewDate { get; set; }

        public PipReviewRating Rating { get; set; }

        [Required, MaxLength(3000)]
        public string Notes { get; set; } = string.Empty;

        public int ByUserId { get; set; }
    }

    // ------------------------------------------------------------------ IDP

    public enum IdpStatus
    {
        Draft = 0,
        Submitted = 1,
        Approved = 2,
        Returned = 3,
        Completed = 4,
        Cancelled = 5,
    }

    public enum IdpActivityType
    {
        Course = 0,
        Assignment = 1,
        Mentoring = 2,
        Reading = 3,
        Certification = 4,
        Other = 5,
    }

    public enum IdpItemStatus
    {
        NotStarted = 0,
        InProgress = 1,
        Done = 2,
        Cancelled = 3,
    }

    /// <summary>Individual development plan: competencies to grow and the activities to get there.</summary>
    public class IdpModel : BaseModel
    {
        public int UserId { get; set; }
        public AppUser? User { get; set; }

        public int? ManagerId { get; set; }

        [Required, MaxLength(150)]
        public string Title { get; set; } = string.Empty;

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        /// <summary>Where the employee wants to grow (next job, role…).</summary>
        [MaxLength(1000)]
        public string? CareerAspiration { get; set; }

        /// <summary>Target job (career path).</summary>
        public int? TargetJobPositionId { get; set; }

        public IdpStatus Status { get; set; } = IdpStatus.Draft;

        public DateTime? SubmittedAt { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public int? ApprovedBy { get; set; }

        [MaxLength(1000)]
        public string? ReturnNote { get; set; }

        public DateTime? CompletedAt { get; set; }

        public List<IdpItemModel> Items { get; set; } = new();
    }

    public class IdpItemModel : BaseModel
    {
        public int IdpId { get; set; }
        public IdpModel? Idp { get; set; }

        public int? CompetencyId { get; set; }
        public EvalCompetencyModel? Competency { get; set; }

        public int? CurrentLevel { get; set; }
        public int? TargetLevel { get; set; }

        public IdpActivityType ActivityType { get; set; }

        /// <summary>Course activity: the catalog course (its completion completes the activity).</summary>
        public int? CourseId { get; set; }
        public LoqaHR.Access.Models.Learning.CourseModel? Course { get; set; }

        [Required, MaxLength(250)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        /// <summary>Mentoring: the mentor.</summary>
        public int? MentorId { get; set; }

        public DateTime? DueDate { get; set; }

        public IdpItemStatus Status { get; set; } = IdpItemStatus.NotStarted;

        public int Progress { get; set; }

        [MaxLength(1000)]
        public string? Note { get; set; }

        public DateTime? CompletedAt { get; set; }

        public int SortOrder { get; set; }
    }
}
