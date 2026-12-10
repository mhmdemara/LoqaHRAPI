using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using LoqaHR.Access.Enum;
using LoqaHR.Access.Identity;
using LoqaHR.Access.Models.Base;
using LoqaHR.Access.Models.Evaluation360;
using LoqaHR.Access.Models.RequestsType;

namespace LoqaHR.Access.Models.Learning
{
    // =====================================================================================
    //  Phase 2 / module 2: learning & development — course catalog, sessions, enrollments
    //  (self-request through the workflow, or by the manager / HR), attendance and completion,
    //  mandatory learning plans, the unified learning record and e-learning completions.
    //  Course categories are the existing training types; professional licenses are employee
    //  documents whose type is a professional license.
    // =====================================================================================

    public enum CourseDelivery
    {
        Classroom = 0,
        Online = 1,
        Blended = 2,
        ELearning = 3,
        OnTheJob = 4,
    }

    public enum CourseProvider
    {
        Internal = 0,
        External = 1,
    }

    public enum SessionStatus
    {
        Planned = 0,
        /// <summary>Open for enrollment.</summary>
        Open = 1,
        Completed = 2,
        Cancelled = 3,
    }

    public enum EnrollmentStatus
    {
        /// <summary>Self-request waiting for the approval workflow.</summary>
        PendingApproval = 0,
        Enrolled = 1,
        Rejected = 2,
        Cancelled = 3,
        Completed = 4,
        NoShow = 5,
        Failed = 6,
    }

    public enum EnrollmentSource
    {
        Self = 0,
        Manager = 1,
        Hr = 2,
        LearningPlan = 3,
        Idp = 4,
    }

    public enum LearningRecordType
    {
        Course = 0,
        ExternalTraining = 1,
        ELearning = 2,
        Certification = 3,
        Other = 4,
    }

    public enum LearningRecordSource
    {
        /// <summary>Completion of an enrollment.</summary>
        Enrollment = 0,
        /// <summary>Approved training request.</summary>
        TrainingRequest = 1,
        /// <summary>E-learning platform (file or API).</summary>
        Import = 2,
        /// <summary>Entered by HR.</summary>
        Manual = 3,
    }

    public enum PlanTargetType
    {
        AllEmployees = 0,
        Department = 1,
        JobPosition = 2,
        Employee = 3,
    }

    /// <summary>A course of the catalog.</summary>
    public class CourseModel : BaseModel
    {
        [Required, MaxLength(30)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [MaxLength(3000)]
        public string? Description { get; set; }

        /// <summary>Category (training type).</summary>
        public int? CategoryId { get; set; }
        public TrainingTypeModel? Category { get; set; }

        public CourseDelivery Delivery { get; set; }
        public CourseProvider Provider { get; set; }

        [MaxLength(150)]
        public string? ProviderName { get; set; }

        [Column(TypeName = "decimal(6,1)")]
        public decimal DurationHours { get; set; }

        /// <summary>Cost per participant.</summary>
        [Column(TypeName = "decimal(18,2)")]
        public decimal Cost { get; set; }

        /// <summary>E-learning: link on the learning platform.</summary>
        [MaxLength(500)]
        public string? Url { get; set; }

        /// <summary>Course id on the e-learning platform (to match imported completions).</summary>
        [MaxLength(100)]
        public string? ExternalCode { get; set; }

        /// <summary>The completion must be renewed after this many months (e.g. safety); null = never.</summary>
        public int? ValidityMonths { get; set; }

        /// <summary>Employees can request it themselves.</summary>
        public bool SelfEnroll { get; set; } = true;

        public bool IsActive { get; set; } = true;

        public List<CourseCompetencyModel> Competencies { get; set; } = new();
    }

    /// <summary>Competency a course develops, up to a level.</summary>
    public class CourseCompetencyModel : BaseModel
    {
        public int CourseId { get; set; }
        public CourseModel? Course { get; set; }

        public int CompetencyId { get; set; }
        public EvalCompetencyModel? Competency { get; set; }

        /// <summary>1..5</summary>
        public int Level { get; set; }
    }

    /// <summary>A scheduled run of a course.</summary>
    public class CourseSessionModel : BaseModel
    {
        public int CourseId { get; set; }
        public CourseModel? Course { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        /// <summary>Requests close on this date.</summary>
        public DateTime? EnrollmentDeadline { get; set; }

        [MaxLength(200)]
        public string? Location { get; set; }

        [MaxLength(500)]
        public string? OnlineLink { get; set; }

        [MaxLength(150)]
        public string? Instructor { get; set; }

        /// <summary>0 = no limit.</summary>
        public int Capacity { get; set; }

        public SessionStatus Status { get; set; } = SessionStatus.Planned;

        [MaxLength(1000)]
        public string? Notes { get; set; }
    }

    /// <summary>An employee in a session (or in a self-paced e-learning course).</summary>
    public class EnrollmentModel : BaseModel
    {
        public int CourseId { get; set; }
        public CourseModel? Course { get; set; }

        /// <summary>null = self-paced (e-learning).</summary>
        public int? SessionId { get; set; }
        public CourseSessionModel? Session { get; set; }

        public int UserId { get; set; }
        public AppUser? User { get; set; }

        public EnrollmentSource Source { get; set; }

        /// <summary>Learning plan / IDP activity that asked for it.</summary>
        public int? LearningPlanId { get; set; }
        public int? IdpItemId { get; set; }

        public EnrollmentStatus Status { get; set; }

        [MaxLength(1000)]
        public string? Reason { get; set; }

        public int RequestedBy { get; set; }
        public int? ApprovedBy { get; set; }
        public DateTime? ApprovedOn { get; set; }

        public DateTime? CompletedOn { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? Score { get; set; }

        [Column(TypeName = "decimal(6,1)")]
        public decimal? Hours { get; set; }

        [MaxLength(100)]
        public string? CertificateNumber { get; set; }

        /// <summary>Post-course evaluation by the participant: 1..5.</summary>
        public int? FeedbackRating { get; set; }

        [MaxLength(2000)]
        public string? FeedbackComment { get; set; }

        public DateTime? FeedbackAt { get; set; }
    }

    /// <summary>
    /// One line of an employee's learning history: completed courses (any source), approved external
    /// training and imported e-learning completions.
    /// </summary>
    public class LearningRecordModel : BaseModel
    {
        public int UserId { get; set; }
        public AppUser? User { get; set; }

        public LearningRecordType Type { get; set; }
        public LearningRecordSource Source { get; set; }

        [Required, MaxLength(250)]
        public string Title { get; set; } = string.Empty;

        public int? CourseId { get; set; }
        public CourseModel? Course { get; set; }

        public int? EnrollmentId { get; set; }
        public int? TrainingRequestId { get; set; }

        [MaxLength(150)]
        public string? Provider { get; set; }

        public DateTime CompletedOn { get; set; }

        [Column(TypeName = "decimal(6,1)")]
        public decimal Hours { get; set; }

        [Column(TypeName = "decimal(5,2)")]
        public decimal? Score { get; set; }

        [MaxLength(100)]
        public string? CertificateNumber { get; set; }

        /// <summary>Must be renewed by then (course validity).</summary>
        public DateTime? ExpiresOn { get; set; }

        [MaxLength(1000)]
        public string? Notes { get; set; }
    }

    /// <summary>Mandatory courses for a group of employees (job, department, named people or everyone).</summary>
    public class LearningPlanModel : BaseModel
    {
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        /// <summary>Counted from this date (or the hire date when later).</summary>
        public DateTime StartDate { get; set; }

        /// <summary>Days to complete the courses after the start / hire date.</summary>
        public int DueDays { get; set; } = 30;

        public bool IsActive { get; set; } = true;

        public List<LearningPlanCourseModel> Courses { get; set; } = new();
        public List<LearningPlanTargetModel> Targets { get; set; } = new();
    }

    public class LearningPlanCourseModel : BaseModel
    {
        public int PlanId { get; set; }
        public LearningPlanModel? Plan { get; set; }

        public int CourseId { get; set; }
        public CourseModel? Course { get; set; }
    }

    public class LearningPlanTargetModel : BaseModel
    {
        public int PlanId { get; set; }
        public LearningPlanModel? Plan { get; set; }

        public PlanTargetType TargetType { get; set; }

        /// <summary>Department code, job position id or user id (as text); empty for everyone.</summary>
        [MaxLength(50)]
        public string? TargetValue { get; set; }
    }
}
