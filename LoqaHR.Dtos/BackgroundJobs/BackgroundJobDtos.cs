using System.ComponentModel.DataAnnotations;
using LoqaHR.Access.Models.BackgroundJobs;

namespace LoqaHR.Dtos.BackgroundJobs
{
    public class BackgroundJobFilterDto
    {
        public int? PageIndex { get; set; }
        public int? PageSize { get; set; }
        public BackgroundJobStatus? Status { get; set; }
        public string? JobType { get; set; }
        public string? Queue { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        /// <summary>Searches job type, correlation id and last error.</summary>
        public string? Search { get; set; }
    }

    public class BackgroundJobDto
    {
        public Guid Id { get; set; }
        public string JobType { get; set; } = string.Empty;
        public string Queue { get; set; } = string.Empty;
        public int Priority { get; set; }
        public BackgroundJobStatus Status { get; set; }
        public int Attempts { get; set; }
        public int MaxAttempts { get; set; }
        public DateTime RunAt { get; set; }
        public string? LockedBy { get; set; }
        public string? LastError { get; set; }
        public string? CorrelationId { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public long? DurationMs { get; set; }
    }

    /// <summary>One job with its payload and result.</summary>
    public class BackgroundJobDetailsDto : BackgroundJobDto
    {
        public string Payload { get; set; } = "{}";
        public string? Result { get; set; }
        public string? IdempotencyKey { get; set; }
    }

    public class CreateBackgroundJobDto
    {
        [Required, StringLength(150)]
        public string JobType { get; set; } = string.Empty;

        /// <summary>JSON payload of the job type.</summary>
        public string Payload { get; set; } = "{}";

        [StringLength(50)]
        public string? Queue { get; set; }

        public int Priority { get; set; }

        [Range(1, 50)]
        public int? MaxAttempts { get; set; }

        /// <summary>Run later (UTC). Empty = now.</summary>
        public DateTime? RunAt { get; set; }
    }

    public class BackgroundJobStatsDto
    {
        public int Pending { get; set; }
        public int Scheduled { get; set; }
        public int Processing { get; set; }
        public int Succeeded { get; set; }
        public int DeadLetter { get; set; }
        public int Cancelled { get; set; }
        public int SucceededLast24h { get; set; }
        public int FailedAttemptsLast24h { get; set; }
        public double? AvgDurationMsLast24h { get; set; }
        public string[] RegisteredJobTypes { get; set; } = Array.Empty<string>();
    }

    public class CreateRecurringJobDto
    {
        [Required, StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string JobType { get; set; } = string.Empty;

        public string Payload { get; set; } = "{}";

        [StringLength(50)]
        public string? Queue { get; set; }

        [Range(1, 525600)]
        public int? IntervalMinutes { get; set; }

        /// <summary>"HH:mm" UTC</summary>
        public string? DailyAtUtc { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class UpdateRecurringJobDto : CreateRecurringJobDto
    {
        public int Id { get; set; }
    }

    public class RecurringJobDto : UpdateRecurringJobDto
    {
        public DateTime NextRunAt { get; set; }
        public DateTime? LastRunAt { get; set; }
        public Guid? LastJobId { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
