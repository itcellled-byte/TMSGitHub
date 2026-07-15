using Microsoft.EntityFrameworkCore;
using TMS.Web.Data;
using TMS.Web.Models;

namespace TMS.Web.Repositories
{
    public interface ITransferApplicationRepository
    {
        Task<bool> HasActiveApplicationAsync(int employeeId);
        Task<List<TransferApplication>> GetAllAsync(int? employeeId = null);
        Task<TransferApplication?> GetByIdAsync(int applicationId);
        Task<TransferApplication> AddAsync(TransferApplication application);
        Task UpdateAsync(TransferApplication application);
        Task DeleteAsync(int applicationId);
    }

    public class TransferApplicationRepository : ITransferApplicationRepository
    {
        private readonly ApplicationDbContext _context;
        public TransferApplicationRepository(ApplicationDbContext context) { _context = context; }

        public async Task<bool> HasActiveApplicationAsync(int employeeId) =>
            await _context.TransferApplications.AnyAsync(a =>
                a.EmployeeId == employeeId &&
                (a.Status == ApplicationStatus.Submitted || a.Status == ApplicationStatus.Approved));

        public async Task<List<TransferApplication>> GetAllAsync(int? employeeId = null)
        {
            var query = _context.TransferApplications.Include(a => a.Employee).AsQueryable();
            if (employeeId.HasValue) query = query.Where(a => a.EmployeeId == employeeId.Value);
            return await query.OrderByDescending(a => a.ApplicationDate).AsNoTracking().ToListAsync();
        }

        public async Task<TransferApplication?> GetByIdAsync(int applicationId) =>
            await _context.TransferApplications.Include(a => a.Employee)
                .FirstOrDefaultAsync(a => a.ApplicationId == applicationId);

        public async Task<TransferApplication> AddAsync(TransferApplication application)
        {
            _context.TransferApplications.Add(application);
            await _context.SaveChangesAsync();
            return application;
        }

        public async Task UpdateAsync(TransferApplication application)
        {
            _context.TransferApplications.Update(application);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int applicationId)
        {
            var app = await _context.TransferApplications.FindAsync(applicationId);
            if (app != null)
            {
                _context.TransferApplications.Remove(app);
                await _context.SaveChangesAsync();
            }
        }
    }
}
