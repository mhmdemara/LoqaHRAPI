using System.ComponentModel.DataAnnotations;
using LoqaHR.Access.Models.Base;

namespace LoqaHR.Access.Models.Reports
{
    // =====================================================================================
    //  Phase 3: reports — saved custom reports (report builder) and the keys of the Power BI
    //  data feed. The standard reports (headcount, turnover, Nitaqat, payroll…) need no table.
    // =====================================================================================

    /// <summary>A custom report: a dataset with its columns, filters, grouping and chart.</summary>
    public class ReportDefinitionModel : BaseModel
    {
        [Required, MaxLength(150)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        /// <summary>Dataset key (employees, contracts, leaves…).</summary>
        [Required, MaxLength(50)]
        public string Dataset { get; set; } = string.Empty;

        /// <summary>The builder's configuration (JSON): fields, filters, group by, aggregates, sort, chart.</summary>
        [Required]
        public string ConfigJson { get; set; } = "{}";

        public int OwnerId { get; set; }

        /// <summary>Visible to every HR user (otherwise to its owner only).</summary>
        public bool IsShared { get; set; }

        public DateTime? LastRunAt { get; set; }
    }

    /// <summary>
    /// A key that lets Power BI (or another BI tool) read the company's datasets through the data feed.
    /// Only its SHA-256 is kept; the key itself is shown once when created.
    /// </summary>
    public class BiFeedKeyModel : BaseModel
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        /// <summary>First characters, to recognise the key in the list.</summary>
        [Required, MaxLength(16)]
        public string Prefix { get; set; } = string.Empty;

        [Required, MaxLength(64)]
        public string KeyHash { get; set; } = string.Empty;

        /// <summary>Comma-separated datasets; empty = all.</summary>
        [MaxLength(500)]
        public string? Datasets { get; set; }

        public DateTime? ExpiresAt { get; set; }
        public DateTime? LastUsedAt { get; set; }
        public DateTime? RevokedAt { get; set; }
    }
}
