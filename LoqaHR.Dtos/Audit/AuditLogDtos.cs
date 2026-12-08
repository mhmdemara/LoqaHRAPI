namespace LoqaHR.Dtos.Audit
{
    public class AuditLogFilterDto
    {
        public int? PageIndex { get; set; }
        public int? PageSize { get; set; }
        public string? EntityName { get; set; }
        public string? EntityId { get; set; }
        /// <summary>Added | Modified | Deleted</summary>
        public string? Action { get; set; }
        public int? UserId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        /// <summary>Searches user name, path and the changed values.</summary>
        public string? Search { get; set; }
    }

    public class AuditLogDto
    {
        public long Id { get; set; }
        public int? TenantId { get; set; }
        public string EntityName { get; set; } = "";
        public string? EntityId { get; set; }
        public string Action { get; set; } = "";
        /// <summary>JSON array [{ field, old, new }]</summary>
        public string Changes { get; set; } = "[]";
        public int? UserId { get; set; }
        public string? UserName { get; set; }
        public string? IpAddress { get; set; }
        public string? Path { get; set; }
        /// <summary>UTC</summary>
        public DateTime CreatedAt { get; set; }
    }
}
