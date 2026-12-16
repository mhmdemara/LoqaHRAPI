using LoqaHR.Access.Models.Base;
using System;
using System.ComponentModel.DataAnnotations;

namespace LoqaHR.Access.Models.Integration
{
    /// <summary>
    /// One record to send to D365 (an approved request or an asset change).
    /// Rows are added in the same save as the approval, and the recurring job "erp.outbox-push" sends them
    /// with retries. A record is sent at most once successfully: (TenantId, TargetEntity, EntityId) is unique,
    /// and the D365 operations ignore a request id they already have.
    /// </summary>
    public class ErpOutboxModel : BaseModel
    {
        /// <summary>Workflow target entity (LeaveRequests, LoanRequests, AssetChangeRequests…).</summary>
        [StringLength(60)]
        public string TargetEntity { get; set; } = "";

        public int EntityId { get; set; }

        public ErpOutboxStatus Status { get; set; } = ErpOutboxStatus.Pending;

        public int Attempts { get; set; }

        public DateTime NextAttemptAt { get; set; } = DateTime.UtcNow;

        public DateTime? SentAt { get; set; }

        [StringLength(2000)]
        public string? LastError { get; set; }

        /// <summary>D365 answer text (document number or warning) of the successful send.</summary>
        [StringLength(500)]
        public string? ErpReference { get; set; }

        /// <summary>The last payload sent (for support).</summary>
        public string? LastPayload { get; set; }
    }

    public enum ErpOutboxStatus
    {
        Pending = 0,
        Sent = 1,
        /// <summary>Gave up after the maximum attempts, or the data is not valid (e.g. missing ERP code): needs a fix + retry.</summary>
        Failed = 2,
        /// <summary>Removed from the queue by an admin.</summary>
        Skipped = 3
    }
}
