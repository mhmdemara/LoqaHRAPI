using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LoqaHR.Access.Models.Audit
{
    /// <summary>
    /// One saved change of one row: who changed what, when, from where.
    /// Written by AppDbContext.SaveChanges (see AuditTrail), never by hand.
    /// Not a BaseModel on purpose: SaveChanges must not stamp or audit its own audit rows.
    /// </summary>
    [Table("AuditLogs")]
    public class AuditLogEntry
    {
        [Key]
        public long Id { get; set; }

        /// <summary>Company of the changed row (null for rows that have no company, e.g. roles).</summary>
        public int? TenantId { get; set; }

        /// <summary>CLR name of the changed entity, e.g. LeaveTypeModel, AppUser.</summary>
        [Required, StringLength(150)]
        public string EntityName { get; set; } = string.Empty;

        /// <summary>Primary key of the changed row (composite keys joined with ",").</summary>
        [StringLength(150)]
        public string? EntityId { get; set; }

        [Required, StringLength(20)]
        public string Action { get; set; } = AuditActions.Modified;

        /// <summary>JSON array: [{ "field": "Name", "old": "A", "new": "B" }]. Secrets are masked.</summary>
        public string Changes { get; set; } = "[]";

        public int? UserId { get; set; }

        [StringLength(256)]
        public string? UserName { get; set; }

        [StringLength(64)]
        public string? IpAddress { get; set; }

        /// <summary>API path of the request that made the change (empty for background jobs).</summary>
        [StringLength(300)]
        public string? Path { get; set; }

        /// <summary>UTC.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

    public static class AuditActions
    {
        public const string Added = "Added";
        public const string Modified = "Modified";
        public const string Deleted = "Deleted";
    }
}
