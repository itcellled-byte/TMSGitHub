using Microsoft.EntityFrameworkCore;
using TMS.Web.Data;
using TMS.Web.DTOs;
using TMS.Web.Models;

namespace TMS.Web.Repositories
{
    public interface IPostEmpRepository
    {
        Task<PostEmp?> GetByIdAsync(int postEmpId);
        Task<PagedResult<PostEmp>> SearchAsync(PostEmpFilterDto filter);
        Task<PostEmp> AddAsync(PostEmp post);
        Task UpdateAsync(PostEmp post);
        Task DeleteAsync(int postEmpId);
    }

    public class PostEmpRepository : IPostEmpRepository
    {
        private readonly ApplicationDbContext _context;
        public PostEmpRepository(ApplicationDbContext context) { _context = context; }

        public async Task<PostEmp?> GetByIdAsync(int postEmpId) =>
            await _context.PostEmps
                .Include(p => p.District).Include(p => p.Taluka).Include(p => p.City).Include(p => p.OfficeEmp)
                .Include(p => p.OccupiedBy)
                .FirstOrDefaultAsync(p => p.PostEmpId == postEmpId);

        private IQueryable<PostEmp> ApplyFilter(PostEmpFilterDto filter)
        {
            var query = _context.PostEmps
                .Include(p => p.District).Include(p => p.Taluka).Include(p => p.OfficeEmp).Include(p => p.OccupiedBy)
                .AsQueryable();

            if (filter.ClassType.HasValue) query = query.Where(p => p.ClassType == filter.ClassType.Value);
            if (filter.Status.HasValue) query = query.Where(p => p.CurrentStatus == filter.Status.Value);
            if (filter.DistrictId.HasValue) query = query.Where(p => p.DistrictId == filter.DistrictId.Value);
            if (filter.TalukaId.HasValue) query = query.Where(p => p.TalukaId == filter.TalukaId.Value);
            if (filter.CityId.HasValue) query = query.Where(p => p.CityId == filter.CityId.Value);
            if (filter.OfficeEmpId.HasValue) query = query.Where(p => p.OfficeEmpId == filter.OfficeEmpId.Value);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = filter.Search.Trim();
                query = query.Where(p => p.Designation.Contains(s) || (p.OfficeEmp != null && p.OfficeEmp.OfficeName.Contains(s)));
            }

            return query;
        }

        public async Task<PagedResult<PostEmp>> SearchAsync(PostEmpFilterDto filter)
        {
            var query = ApplyFilter(filter);
            var totalCount = await query.CountAsync();

            var items = await query
                .OrderBy(p => p.PostEmpId)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .AsNoTracking()
                .ToListAsync();

            return new PagedResult<PostEmp> { Items = items, TotalCount = totalCount, Page = filter.Page, PageSize = filter.PageSize };
        }

        public async Task<PostEmp> AddAsync(PostEmp post)
        {
            _context.PostEmps.Add(post);
            await _context.SaveChangesAsync();
            return post;
        }

        public async Task UpdateAsync(PostEmp post)
        {
            _context.PostEmps.Update(post);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int postEmpId)
        {
            var post = await _context.PostEmps.FindAsync(postEmpId);
            if (post != null)
            {
                _context.PostEmps.Remove(post);
                await _context.SaveChangesAsync();
            }
        }
    }
}
