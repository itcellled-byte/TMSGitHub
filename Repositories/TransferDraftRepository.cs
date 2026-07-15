using Microsoft.EntityFrameworkCore;
using TMS.Web.Data;
using TMS.Web.Models;

namespace TMS.Web.Repositories
{
    public interface ITransferDraftRepository
    {
        Task<List<TransferDraftAllocation>> GetForUserAsync(string userId, string sessionName);

        /// <summary>Wipes this user's existing staged rows FOR THIS SESSION and inserts the
        /// given set, in order. Used by "Save Session" — it always saves the whole
        /// currently-shown table, not an incremental diff. Other sessions are untouched.</summary>
        Task ReplaceForUserAsync(string userId, string sessionName, List<TransferDraftAllocation> rows);

        Task ClearForUserAsync(string userId, string sessionName);

        /// <summary>Removes specific rows by id (used after a successful partial commit,
        /// to drop only the rows that were actually applied).</summary>
        Task RemoveAsync(IEnumerable<int> draftIds);

        /// <summary>Distinct session names this user has ever saved a draft or settings
        /// under (most-recently-updated first).</summary>
        Task<List<string>> GetSessionNamesAsync(string userId);

        /// <summary>Removes every draft row for this named session (used by Delete Session).</summary>
        Task DeleteSessionAsync(string userId, string sessionName);
    }

    public class TransferDraftRepository : ITransferDraftRepository
    {
        private readonly ApplicationDbContext _context;
        public TransferDraftRepository(ApplicationDbContext context) { _context = context; }

        public async Task<List<TransferDraftAllocation>> GetForUserAsync(string userId, string sessionName) =>
            await _context.TransferDraftAllocations
                .Where(d => d.CreatedByUserId == userId && d.SessionName == sessionName)
                .OrderBy(d => d.SequenceOrder)
                .ToListAsync();

        public async Task ReplaceForUserAsync(string userId, string sessionName, List<TransferDraftAllocation> rows)
        {
            var existing = await _context.TransferDraftAllocations
                .Where(d => d.CreatedByUserId == userId && d.SessionName == sessionName)
                .ToListAsync();
            _context.TransferDraftAllocations.RemoveRange(existing);

            var seq = 1;
            foreach (var row in rows)
            {
                row.DraftId = 0;
                row.CreatedByUserId = userId;
                row.SessionName = sessionName;
                row.SequenceOrder = seq++;
                row.CreatedOn = DateTime.UtcNow;
                _context.TransferDraftAllocations.Add(row);
            }

            await _context.SaveChangesAsync();
        }

        public async Task ClearForUserAsync(string userId, string sessionName)
        {
            var existing = await _context.TransferDraftAllocations
                .Where(d => d.CreatedByUserId == userId && d.SessionName == sessionName)
                .ToListAsync();
            _context.TransferDraftAllocations.RemoveRange(existing);
            await _context.SaveChangesAsync();
        }

        public async Task RemoveAsync(IEnumerable<int> draftIds)
        {
            var ids = draftIds.ToList();
            var rows = await _context.TransferDraftAllocations
                .Where(d => ids.Contains(d.DraftId))
                .ToListAsync();
            _context.TransferDraftAllocations.RemoveRange(rows);
            await _context.SaveChangesAsync();
        }

        public async Task<List<string>> GetSessionNamesAsync(string userId)
        {
            var fromDrafts = await _context.TransferDraftAllocations
                .Where(d => d.CreatedByUserId == userId)
                .Select(d => new { d.SessionName, d.CreatedOn })
                .ToListAsync();
            var fromSettings = await _context.TransferSuggestionSessionSettings
                .Where(s => s.UserId == userId)
                .Select(s => new { s.SessionName, CreatedOn = s.UpdatedAtUtc })
                .ToListAsync();

            return fromDrafts.Select(x => (x.SessionName, x.CreatedOn))
                .Concat(fromSettings.Select(x => (x.SessionName, x.CreatedOn)))
                .GroupBy(x => x.SessionName)
                .Select(g => new { Name = g.Key, Latest = g.Max(x => x.CreatedOn) })
                .OrderByDescending(x => x.Latest)
                .Select(x => x.Name)
                .ToList();
        }

        public async Task DeleteSessionAsync(string userId, string sessionName)
        {
            var draftRows = await _context.TransferDraftAllocations
                .Where(d => d.CreatedByUserId == userId && d.SessionName == sessionName)
                .ToListAsync();
            _context.TransferDraftAllocations.RemoveRange(draftRows);

            var settingsRow = await _context.TransferSuggestionSessionSettings
                .FirstOrDefaultAsync(s => s.UserId == userId && s.SessionName == sessionName);
            if (settingsRow != null) _context.TransferSuggestionSessionSettings.Remove(settingsRow);

            await _context.SaveChangesAsync();
        }
    }
}
