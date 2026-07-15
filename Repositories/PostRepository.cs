using Microsoft.EntityFrameworkCore;
using TMS.Web.Data;
using TMS.Web.DTOs;
using TMS.Web.Models;

namespace TMS.Web.Repositories
{
    public interface IPostRepository
    {
        Task<Post?> GetByIdAsync(int postId);
        Task<PagedResult<Post>> SearchAsync(PostFilterDto filter);
        Task<List<Post>> GetAllForExportAsync(PostFilterDto filter);
        Task<List<Post>> GetBySelectionAsync(PostSelectionMode mode, ClassType classType, int? districtId = null, int? talukaId = null, int? cityId = null, int? officeId = null);

        Task<Post> AddAsync(Post post);
        Task UpdateAsync(Post post);
        Task DeleteAsync(int postId);

        Task MarkVacantAsync(int postId);
        Task AssignEmployeeAsync(int postId, int employeeId, DateTime occupiedSince);

        Task SetAdditionalChargeAsync(int postId, int employeeId, DateTime since);
        Task RevokeAdditionalChargeAsync(int postId);
    }

    public class PostRepository : IPostRepository
    {
        private readonly ApplicationDbContext _context;
        public PostRepository(ApplicationDbContext context) { _context = context; }

        public async Task<Post?> GetByIdAsync(int postId) =>
            await _context.Posts
                .Include(p => p.District).Include(p => p.Taluka).Include(p => p.City).Include(p => p.Office)
                .Include(p => p.OccupiedBy).Include(p => p.AdditionalChargeEmployee)
                .FirstOrDefaultAsync(p => p.PostId == postId);

        private IQueryable<Post> ApplyFilter(PostFilterDto filter)
        {
            var query = _context.Posts
                .Include(p => p.District).Include(p => p.Taluka).Include(p => p.Office).Include(p => p.OccupiedBy).Include(p => p.AdditionalChargeEmployee)
                .AsQueryable();

            if (filter.ClassType.HasValue) query = query.Where(p => p.ClassType == filter.ClassType.Value);
            if (filter.Status.HasValue) query = query.Where(p => p.CurrentStatus == filter.Status.Value);
            if (filter.DistrictId.HasValue) query = query.Where(p => p.DistrictId == filter.DistrictId.Value);
            if (filter.TalukaId.HasValue) query = query.Where(p => p.TalukaId == filter.TalukaId.Value);
            if (filter.CityId.HasValue) query = query.Where(p => p.CityId == filter.CityId.Value);
            if (filter.OfficeId.HasValue) query = query.Where(p => p.OfficeId == filter.OfficeId.Value);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var s = filter.Search.Trim();
                query = query.Where(p => p.Designation.Contains(s) || (p.Office != null && p.Office.OfficeName.Contains(s)));
            }

            return query;
        }

        public async Task<PagedResult<Post>> SearchAsync(PostFilterDto filter)
        {
            var query = ApplyFilter(filter);
            var totalCount = await query.CountAsync();

            var items = await query
                .OrderBy(p => p.PostId)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .AsNoTracking()
                .ToListAsync();

            return new PagedResult<Post>
            {
                Items = items,
                TotalCount = totalCount,
                Page = filter.Page,
                PageSize = filter.PageSize
            };
        }

        public async Task<List<Post>> GetAllForExportAsync(PostFilterDto filter) =>
            await ApplyFilter(filter).AsNoTracking().OrderBy(p => p.PostId).ToListAsync();

        public async Task<List<Post>> GetBySelectionAsync(
            PostSelectionMode mode, ClassType classType,
            int? districtId = null, int? talukaId = null, int? cityId = null, int? officeId = null)
        {
            var query = _context.Posts.Include(p => p.District).Include(p => p.Taluka).Include(p => p.Office).Include(p => p.OccupiedBy).Include(p => p.AdditionalChargeEmployee)
                .Where(p => p.ClassType == classType).AsQueryable();

            query = mode switch
            {
                PostSelectionMode.VacantOnly => query.Where(p => p.CurrentStatus == PostStatus.Vacant),
                PostSelectionMode.FilledOnly => query.Where(p => p.CurrentStatus == PostStatus.Filled),
                _ => query
            };

            if (districtId.HasValue) query = query.Where(p => p.DistrictId == districtId.Value);
            if (talukaId.HasValue) query = query.Where(p => p.TalukaId == talukaId.Value);
            if (cityId.HasValue) query = query.Where(p => p.CityId == cityId.Value);
            if (officeId.HasValue) query = query.Where(p => p.OfficeId == officeId.Value);

            return await query.AsNoTracking().ToListAsync();
        }

        public async Task<Post> AddAsync(Post post)
        {
            _context.Posts.Add(post);
            await _context.SaveChangesAsync();
            return post;
        }

        public async Task UpdateAsync(Post post)
        {
            _context.Posts.Update(post);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int postId)
        {
            var post = await _context.Posts.FindAsync(postId);
            if (post != null)
            {
                _context.Posts.Remove(post);
                await _context.SaveChangesAsync();
            }
        }

        public async Task MarkVacantAsync(int postId)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.PostId == postId)
                ?? throw new InvalidOperationException($"Post {postId} not found.");
            post.CurrentStatus = PostStatus.Vacant;
            post.OccupiedByEmployeeId = null;
            post.OccupiedSince = null;
            post.IsDeputation = false;
            post.IsLoanService = false;
            await _context.SaveChangesAsync();
        }

        public async Task AssignEmployeeAsync(int postId, int employeeId, DateTime occupiedSince)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.PostId == postId)
                ?? throw new InvalidOperationException($"Post {postId} not found.");
            post.CurrentStatus = PostStatus.Filled;
            post.OccupiedByEmployeeId = employeeId;
            post.OccupiedSince = occupiedSince;
            await _context.SaveChangesAsync();
        }

        // Additional charge is intentionally independent of CurrentStatus/OccupiedByEmployeeId —
        // the post stays substantively Vacant; this just records who's also covering it.
        public async Task SetAdditionalChargeAsync(int postId, int employeeId, DateTime since)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.PostId == postId)
                ?? throw new InvalidOperationException($"Post {postId} not found.");
            post.AdditionalChargeEmployeeId = employeeId;
            post.AdditionalChargeSince = since;
            await _context.SaveChangesAsync();
        }

        public async Task RevokeAdditionalChargeAsync(int postId)
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.PostId == postId)
                ?? throw new InvalidOperationException($"Post {postId} not found.");
            post.AdditionalChargeEmployeeId = null;
            post.AdditionalChargeSince = null;
            await _context.SaveChangesAsync();
        }
    }
}
