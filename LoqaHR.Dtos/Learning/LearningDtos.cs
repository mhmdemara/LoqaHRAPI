using System;
using System.Collections.Generic;
using LoqaHR.Access.Models.Learning;
using LoqaHR.Dtos.Performance;

namespace LoqaHR.Dtos.Learning
{
    // ====================================================================== catalog

    public class CourseCompetencyDto
    {
        public int CompetencyId { get; set; }
        public string? CompetencyName { get; set; }
        public int Level { get; set; }
    }

    public class CourseDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public CourseDelivery Delivery { get; set; }
        public CourseProvider Provider { get; set; }
        public string? ProviderName { get; set; }
        public decimal DurationHours { get; set; }
        public decimal Cost { get; set; }
        public string? Url { get; set; }
        public string? ExternalCode { get; set; }
        public int? ValidityMonths { get; set; }
        public bool SelfEnroll { get; set; }
        public bool IsActive { get; set; }
        public List<CourseCompetencyDto> Competencies { get; set; } = new();

        // statistics
        public int UpcomingSessions { get; set; }
        public int Completions { get; set; }
        public decimal? AverageRating { get; set; }

        /// <summary>The caller's current enrollment (catalog view).</summary>
        public EnrollmentStatus? MyStatus { get; set; }
        public bool IsMandatoryForMe { get; set; }
    }

    public class SaveCourseDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int? CategoryId { get; set; }
        public CourseDelivery Delivery { get; set; }
        public CourseProvider Provider { get; set; }
        public string? ProviderName { get; set; }
        public decimal DurationHours { get; set; }
        public decimal Cost { get; set; }
        public string? Url { get; set; }
        public string? ExternalCode { get; set; }
        public int? ValidityMonths { get; set; }
        public bool SelfEnroll { get; set; } = true;
        public bool IsActive { get; set; } = true;
        public List<CourseCompetencyDto> Competencies { get; set; } = new();
    }

    public class LookupDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    // ====================================================================== sessions and enrollments

    public class SessionDto
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string CourseCode { get; set; } = string.Empty;
        public CourseDelivery Delivery { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public DateTime? EnrollmentDeadline { get; set; }
        public string? Location { get; set; }
        public string? OnlineLink { get; set; }
        public string? Instructor { get; set; }
        public int Capacity { get; set; }
        public SessionStatus Status { get; set; }
        public string? Notes { get; set; }
        public int Enrolled { get; set; }
        public int Pending { get; set; }
        public int SeatsLeft { get; set; }

        /// <summary>Requests are still accepted.</summary>
        public bool CanRequest { get; set; }
        public EnrollmentStatus? MyStatus { get; set; }
        public int? MyEnrollmentId { get; set; }
    }

    public class LearningSaveSessionDto
    {
        public int Id { get; set; }
        public int CourseId { get; set; }
        public string? StartDate { get; set; }
        public string? EndDate { get; set; }
        public string? EnrollmentDeadline { get; set; }
        public string? Location { get; set; }
        public string? OnlineLink { get; set; }
        public string? Instructor { get; set; }
        public int Capacity { get; set; }
        public SessionStatus Status { get; set; } = SessionStatus.Open;
        public string? Notes { get; set; }
    }

    public class EnrollmentDto
    {
        public int Id { get; set; }
        public PerfPersonDto Employee { get; set; } = new();
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string? CourseCode { get; set; }
        public CourseDelivery Delivery { get; set; }
        public string? Url { get; set; }
        public int? SessionId { get; set; }
        public DateTime? SessionStart { get; set; }
        public DateTime? SessionEnd { get; set; }
        public string? Location { get; set; }
        public string? OnlineLink { get; set; }
        public EnrollmentSource Source { get; set; }
        public EnrollmentStatus Status { get; set; }
        public string? Reason { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedOn { get; set; }
        public decimal? Score { get; set; }
        public decimal? Hours { get; set; }
        public string? CertificateNumber { get; set; }
        public int? FeedbackRating { get; set; }
        public string? FeedbackComment { get; set; }
        public bool CanCancel { get; set; }
        public bool CanGiveFeedback { get; set; }
    }

    public class EnrollRequestDto
    {
        public int CourseId { get; set; }

        /// <summary>null = self-paced e-learning (no session).</summary>
        public int? SessionId { get; set; }
        public string? Reason { get; set; }
        public int? IdpItemId { get; set; }
    }

    /// <summary>Manager / HR enrolls people directly (no approval).</summary>
    public class EnrollPeopleDto
    {
        public int CourseId { get; set; }
        public int? SessionId { get; set; }
        public List<int> UserIds { get; set; } = new();
        public string? Reason { get; set; }
        public int? LearningPlanId { get; set; }
    }

    /// <summary>Attendance / result of one participant.</summary>
    public class AttendanceDto
    {
        public int EnrollmentId { get; set; }

        /// <summary>Completed, NoShow or Failed (Enrolled = not marked yet).</summary>
        public EnrollmentStatus Status { get; set; }
        public decimal? Score { get; set; }
        public decimal? Hours { get; set; }
        public string? CertificateNumber { get; set; }
        public string? CompletedOn { get; set; }
    }

    public class SaveAttendanceDto
    {
        public int SessionId { get; set; }
        public List<AttendanceDto> Rows { get; set; } = new();

        /// <summary>Mark the session completed when every participant is marked.</summary>
        public bool CloseSession { get; set; }
    }

    public class CompleteSelfPacedDto
    {
        public int EnrollmentId { get; set; }
        public decimal? Score { get; set; }
        public decimal? Hours { get; set; }
        public string? CertificateNumber { get; set; }
        public string? CompletedOn { get; set; }
    }

    public class FeedbackDto
    {
        public int EnrollmentId { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
    }

    // ====================================================================== learning record

    public class LearningRecordDto
    {
        public int Id { get; set; }
        public PerfPersonDto Employee { get; set; } = new();
        public LearningRecordType Type { get; set; }
        public LearningRecordSource Source { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? CourseId { get; set; }
        public string? CourseCode { get; set; }
        public string? Provider { get; set; }
        public DateTime CompletedOn { get; set; }
        public decimal Hours { get; set; }
        public decimal? Score { get; set; }
        public string? CertificateNumber { get; set; }
        public DateTime? ExpiresOn { get; set; }
        public bool IsExpired { get; set; }
        public string? Notes { get; set; }
    }

    public class SaveLearningRecordDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public LearningRecordType Type { get; set; }
        public string Title { get; set; } = string.Empty;
        public int? CourseId { get; set; }
        public string? Provider { get; set; }
        public string? CompletedOn { get; set; }
        public decimal Hours { get; set; }
        public decimal? Score { get; set; }
        public string? CertificateNumber { get; set; }
        public string? ExpiresOn { get; set; }
        public string? Notes { get; set; }
    }

    /// <summary>One e-learning completion (file row or API).</summary>
    public class CompletionImportRowDto
    {
        public string? EmployeeCode { get; set; }

        /// <summary>Course code or its e-learning platform code.</summary>
        public string? CourseCode { get; set; }
        public string? CompletedOn { get; set; }
        public decimal? Score { get; set; }
        public decimal? Hours { get; set; }
        public string? CertificateNumber { get; set; }
    }

    public class CompletionImportResultRowDto
    {
        public int Row { get; set; }
        public string? EmployeeCode { get; set; }
        public string? CourseCode { get; set; }
        public string Result { get; set; } = string.Empty;
        public List<string> Errors { get; set; } = new();
    }

    public class CompletionImportResultDto
    {
        public int Total { get; set; }
        public int Imported { get; set; }
        public int Skipped { get; set; }
        public int Failed { get; set; }
        public bool Applied { get; set; }
        public List<CompletionImportResultRowDto> Rows { get; set; } = new();
    }

    // ====================================================================== learning plans

    public class PlanTargetDto
    {
        public PlanTargetType TargetType { get; set; }
        public string? TargetValue { get; set; }

        /// <summary>Department / job / employee name.</summary>
        public string? TargetName { get; set; }
    }

    public class LearningPlanDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime StartDate { get; set; }
        public int DueDays { get; set; }
        public bool IsActive { get; set; }
        public List<LookupDto> Courses { get; set; } = new();
        public List<PlanTargetDto> Targets { get; set; } = new();
        public int Assigned { get; set; }
        public int Completed { get; set; }
        public int Overdue { get; set; }

        /// <summary>% of employee × course pairs completed.</summary>
        public decimal Compliance { get; set; }
    }

    public class SaveLearningPlanDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? StartDate { get; set; }
        public int DueDays { get; set; } = 30;
        public bool IsActive { get; set; } = true;
        public List<int> CourseIds { get; set; } = new();
        public List<PlanTargetDto> Targets { get; set; } = new();
    }

    public enum MandatoryStatus
    {
        Completed = 0,
        InProgress = 1,
        Pending = 2,
        Overdue = 3,
        /// <summary>Completed before, but the completion is no longer valid.</summary>
        Expired = 4,
    }

    /// <summary>One mandatory course of one employee.</summary>
    public class MandatoryCourseDto
    {
        public int PlanId { get; set; }
        public string PlanName { get; set; } = string.Empty;
        public PerfPersonDto Employee { get; set; } = new();
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string? CourseCode { get; set; }
        public DateTime DueDate { get; set; }
        public MandatoryStatus Status { get; set; }
        public DateTime? CompletedOn { get; set; }
        public DateTime? ExpiresOn { get; set; }
    }

    // ====================================================================== licenses (employee documents of a license type)

    public enum LicenseState
    {
        Valid = 0,
        ExpiringSoon = 1,
        Expired = 2,
        NoExpiry = 3,
    }

    public class LicenseDto
    {
        public int DocumentId { get; set; }
        public PerfPersonDto Employee { get; set; } = new();
        public string TypeName { get; set; } = string.Empty;
        public string? Number { get; set; }
        public string? Issuer { get; set; }
        public DateTime? IssueDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public int? DaysLeft { get; set; }
        public LicenseState State { get; set; }
        public bool HasFile { get; set; }
    }

    // ====================================================================== dashboard

    /// <summary>IDP activities asking for a course (or a competency without a course yet).</summary>
    public class TrainingNeedDto
    {
        public int? CourseId { get; set; }
        public string? CourseTitle { get; set; }
        public int? CompetencyId { get; set; }
        public string? CompetencyName { get; set; }
        public int Employees { get; set; }

        /// <summary>Of them, already enrolled or completed.</summary>
        public int Covered { get; set; }
        public List<PerfPersonDto> People { get; set; } = new();
    }

    public class LearningSummaryDto
    {
        public int ActiveCourses { get; set; }
        public int UpcomingSessions { get; set; }
        public int PendingRequests { get; set; }
        public int CompletionsThisYear { get; set; }
        public decimal HoursThisYear { get; set; }
        public decimal? AverageRating { get; set; }
        public decimal? Compliance { get; set; }
        public int OverdueMandatory { get; set; }
        public int LicensesExpiring { get; set; }
        public int LicensesExpired { get; set; }
        public decimal CostThisYear { get; set; }
    }

    /// <summary>What an employee sees on "my learning".</summary>
    public class MyLearningDto
    {
        public List<EnrollmentDto> Enrollments { get; set; } = new();
        public List<MandatoryCourseDto> Mandatory { get; set; } = new();
        public List<LearningRecordDto> Records { get; set; } = new();
        public List<LicenseDto> Licenses { get; set; } = new();
        public decimal HoursThisYear { get; set; }
    }
}
