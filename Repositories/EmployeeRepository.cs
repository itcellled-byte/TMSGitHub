using Microsoft.EntityFrameworkCore;
using TMS.Web.Data;
using TMS.Web.DTOs;
using TMS.Web.Models;

namespace TMS.Web.Repositories
{
    public interface IEmployeeRepository
    {
        Task<Employee?> GetByIdAsync(int employeeId);
        Task<PagedResult<Employee>> SearchAsync(EmployeeFilterDto filter);
        Task<List<Employee>> GetAllForExportAsync(EmployeeFilterDto filter);
        Task<List<Employee>> GetByClassAsync(ClassType classType, int? districtId = null, int? talukaId = null, int? cityId = null, int? officeId = null, int? cadreId = null);

        Task<Employee> AddAsync(Employee employee);
        Task UpdateAsync(Employee employee);
        Task DeleteAsync(int employeeId);
        Task UpdateCurrentPostAsync(int employeeId, int newPostId);

        /// <summary>
        /// Sets (or clears, if postId is null) the employee's current post. When assigning
        /// to a real post, also resets DateOfAppointmentAtPresentPost so their years-at-post
        /// clock starts fresh — matters for eligibility on any later reassignment.
        /// </summary>
        Task SetCurrentPostAsync(int employeeId, int? postId, DateTime? appointedOn = null);
    }

    public class EmployeeRepository : IEmployeeRepository
    {
        private readonly ApplicationDbContext _context;
        public EmployeeRepository(ApplicationDbContext context) { _context = context; }

        public async Task<Employee?> GetByIdAsync(int employeeId) =>
            await _context.Employees
                  .Include(e => e.CurrentPost)
                    .Include(e => e.CurrentOffice)
                    .Include(e => e.District)
                    .Include(e => e.Cadre)
                .FirstOrDefaultAsync(e => e.EmployeeId == employeeId);

        private IQueryable<Employee> ApplyFilter(EmployeeFilterDto filter)
        {
            var query = _context.Employees.Include(e => e.CurrentPost).Include(e => e.CurrentOffice).Include(e => e.District).Include(e => e.Cadre).AsQueryable();

            if (filter.ClassType.HasValue) query = query.Where(e => e.ClassType == filter.ClassType.Value);
            if (filter.EmploymentStatus.HasValue) query = query.Where(e => e.EmploymentStatus == filter.EmploymentStatus.Value);
            if (filter.DistrictId.HasValue) query = query.Where(e => e.DistrictId == filter.DistrictId.Value);
            if (filter.CadreId.HasValue) query = query.Where(e => e.CadreId == filter.CadreId.Value);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = filter.Search.Trim();
                query = query.Where(e => e.EmployeeName.Contains(s) || e.Designation.Contains(s));
            }

            return query;
        }

        public async Task<PagedResult<Employee>> SearchAsync(EmployeeFilterDto filter)
        {
            var query = ApplyFilter(filter);
            var totalCount = await query.CountAsync();
            var items = await query.OrderBy(e => e.EmployeeId)
                .Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize)
                .AsNoTracking().ToListAsync();

            return new PagedResult<Employee> { Items = items, TotalCount = totalCount, Page = filter.Page, PageSize = filter.PageSize };
        }

        public async Task<List<Employee>> GetAllForExportAsync(EmployeeFilterDto filter) =>
            await ApplyFilter(filter).AsNoTracking().OrderBy(e => e.EmployeeId).ToListAsync();

        public async Task<List<Employee>> GetByClassAsync(
            ClassType classType, int? districtId = null, int? talukaId = null, int? cityId = null, int? officeId = null, int? cadreId = null)
        {
            var query = _context.Employees.Include(e => e.CurrentPost).Include(e => e.District)
                .Where(e => e.ClassType == classType && e.EmploymentStatus == EmploymentStatus.Active)
                .AsQueryable();

            if (districtId.HasValue) query = query.Where(e => e.DistrictId == districtId.Value);
            if (talukaId.HasValue) query = query.Where(e => e.TalukaId == talukaId.Value);
            if (cityId.HasValue) query = query.Where(e => e.CityId == cityId.Value);
            if (officeId.HasValue) query = query.Where(e => e.CurrentOfficeId == officeId.Value);
            if (cadreId.HasValue) query = query.Where(e => e.CadreId == cadreId.Value);

            return await query.AsNoTracking().ToListAsync();
        }

        public async Task<Employee> AddAsync(Employee employee)
        {
            _context.Employees.Add(employee);
            await _context.SaveChangesAsync();
            return employee;
        }

        public async Task UpdateAsync(Employee employee)
        {
            _context.Employees.Update(employee);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int employeeId)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee != null)
            {
                _context.Employees.Remove(employee);
                await _context.SaveChangesAsync();
            }
        }

        public async Task UpdateCurrentPostAsync(int employeeId, int newPostId)
        {
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.EmployeeId == employeeId)
                ?? throw new InvalidOperationException($"Employee {employeeId} not found.");
            employee.CurrentPostId = newPostId;
            await _context.SaveChangesAsync();
        }

        public async Task SetCurrentPostAsync(int employeeId, int? postId, DateTime? appointedOn = null)
        {
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.EmployeeId == employeeId)
                ?? throw new InvalidOperationException($"Employee {employeeId} not found.");
            employee.CurrentPostId = postId;
            if (postId.HasValue && appointedOn.HasValue)
            {
                employee.DateOfAppointmentAtPresentPost = appointedOn.Value;
            }
            await _context.SaveChangesAsync();
        }
    }
}
