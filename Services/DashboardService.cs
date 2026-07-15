using Microsoft.EntityFrameworkCore;
using TMS.Web.Data;
using TMS.Web.DTOs;
using TMS.Web.Models;

namespace TMS.Web.Services
{
    public interface IDashboardService
    {
        Task<DashboardStatsDto> GetStatsAsync();
    }

    public class DashboardService : IDashboardService
    {
        private readonly ApplicationDbContext _context;
        public DashboardService(ApplicationDbContext context) { _context = context; }

        public async Task<DashboardStatsDto> GetStatsAsync()
        {
            var posts = await _context.Posts
                .Include(p => p.District).Include(p => p.Office)
                .AsNoTracking().ToListAsync();

            var dto = new DashboardStatsDto
            {
                TotalPosts = posts.Count,
                TotalClass1Posts = posts.Count(p => p.ClassType == ClassType.Class1),
                TotalClass2Posts = posts.Count(p => p.ClassType == ClassType.Class2),

                FilledPosts = posts.Count(p => p.CurrentStatus == PostStatus.Filled),
                FilledClass1 = posts.Count(p => p.CurrentStatus == PostStatus.Filled && p.ClassType == ClassType.Class1),
                FilledClass2 = posts.Count(p => p.CurrentStatus == PostStatus.Filled && p.ClassType == ClassType.Class2),

                VacantPosts = posts.Count(p => p.CurrentStatus == PostStatus.Vacant),
                VacantClass1 = posts.Count(p => p.CurrentStatus == PostStatus.Vacant && p.ClassType == ClassType.Class1),
                VacantClass2 = posts.Count(p => p.CurrentStatus == PostStatus.Vacant && p.ClassType == ClassType.Class2),

                DeputationCount = posts.Count(p => p.IsDeputation),
                LoanServiceCount = posts.Count(p => p.IsLoanService)
            };

            dto.DesignationWiseFilled = posts.Where(p => p.CurrentStatus == PostStatus.Filled)
                .GroupBy(p => p.Designation).ToDictionary(g => g.Key, g => g.Count());
            dto.DesignationWiseVacant = posts.Where(p => p.CurrentStatus == PostStatus.Vacant)
                .GroupBy(p => p.Designation).ToDictionary(g => g.Key, g => g.Count());

            dto.DistrictWiseVacancy = posts.Where(p => p.CurrentStatus == PostStatus.Vacant && p.District != null)
                .GroupBy(p => p.District!.DistrictName).ToDictionary(g => g.Key, g => g.Count());

            dto.OfficeTypeWiseVacancy = posts.Where(p => p.CurrentStatus == PostStatus.Vacant && p.Office != null)
                .GroupBy(p => p.Office!.OfficeType.ToString()).ToDictionary(g => g.Key, g => g.Count());

            return dto;
        }
    }
}
