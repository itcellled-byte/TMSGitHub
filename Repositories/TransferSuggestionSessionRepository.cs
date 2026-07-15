using Microsoft.EntityFrameworkCore;
using TMS.Web.Data;
using TMS.Web.Models;

namespace TMS.Web.Repositories
{
    public interface ITransferSuggestionSessionRepository
    {
        Task<TransferSuggestionSessionSettings?> GetForUserAsync(string userId, string sessionName);
        Task UpsertAsync(TransferSuggestionSessionSettings settings);
    }

    public class TransferSuggestionSessionRepository : ITransferSuggestionSessionRepository
    {
        private readonly ApplicationDbContext _context;
        public TransferSuggestionSessionRepository(ApplicationDbContext context) { _context = context; }

        public async Task<TransferSuggestionSessionSettings?> GetForUserAsync(string userId, string sessionName) =>
            await _context.TransferSuggestionSessionSettings
                .FirstOrDefaultAsync(s => s.UserId == userId && s.SessionName == sessionName);

        public async Task UpsertAsync(TransferSuggestionSessionSettings settings)
        {
            var existing = await _context.TransferSuggestionSessionSettings
                .FirstOrDefaultAsync(s => s.UserId == settings.UserId && s.SessionName == settings.SessionName);
            if (existing == null)
            {
                settings.UpdatedAtUtc = DateTime.UtcNow;
                _context.TransferSuggestionSessionSettings.Add(settings);
            }
            else
            {
                existing.ClassType = settings.ClassType;
                existing.CadreId = settings.CadreId;
                existing.MinimumYearsAtPost = settings.MinimumYearsAtPost;
                existing.ApplicationRequirement = settings.ApplicationRequirement;
                existing.EmpDistrictFilterCsv = settings.EmpDistrictFilterCsv;
                existing.PostDistrictFilterCsv = settings.PostDistrictFilterCsv;
                existing.PostTypeFilterCsv = settings.PostTypeFilterCsv;
                existing.EmpRegionFilterCsv = settings.EmpRegionFilterCsv;
                existing.PostRegionFilterCsv = settings.PostRegionFilterCsv;
                existing.PostMinYearsAtPost = settings.PostMinYearsAtPost;
                existing.UpdatedAtUtc = DateTime.UtcNow;
            }
            await _context.SaveChangesAsync();
        }
    }
}
