using Microsoft.EntityFrameworkCore;
using TMS.Web.Data;
using TMS.Web.Models;

namespace TMS.Web.Repositories
{
    public interface IAuditLogRepository
    {
        Task LogAsync(string userId, string userName, string action, string entityName, string entityId, string? details = null);
        Task<List<AuditLog>> GetRecentAsync(int count = 100);
    }

    public class AuditLogRepository : IAuditLogRepository
    {
        private readonly ApplicationDbContext _context;
        public AuditLogRepository(ApplicationDbContext context) { _context = context; }

        public async Task LogAsync(string userId, string userName, string action, string entityName, string entityId, string? details = null)
        {
            _context.AuditLogs.Add(new AuditLog
            {
                UserId = userId,
                UserName = userName,
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                Details = details,
                TimestampUtc = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();
        }

        public async Task<List<AuditLog>> GetRecentAsync(int count = 100) =>
            await _context.AuditLogs.OrderByDescending(a => a.TimestampUtc).Take(count).AsNoTracking().ToListAsync();
    }
}
