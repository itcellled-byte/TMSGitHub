namespace TMS.Web.Models
{
    /// <summary>
    /// Records every create/update/delete/allocation action for the Audit Logging security requirement.
    /// </summary>
    public class AuditLog
    {
        public int AuditLogId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;       // e.g. "Create", "Update", "Delete", "Allocate"
        public string EntityName { get; set; } = string.Empty;   // e.g. "Post", "Employee", "TransferApplication"
        public string EntityId { get; set; } = string.Empty;
        public string? Details { get; set; }
        public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
    }
}
