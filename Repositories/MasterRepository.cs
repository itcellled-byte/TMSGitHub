using Microsoft.EntityFrameworkCore;
using TMS.Web.Data;
using TMS.Web.Models;

namespace TMS.Web.Repositories
{
    public interface IMasterRepository
    {
        Task<List<District>> GetDistrictsAsync();
        Task<List<Taluka>> GetTalukasAsync(int? districtId = null);
        Task<List<City>> GetCitiesAsync(int? talukaId = null);
        Task<List<Office>> GetOfficesAsync(int? districtId = null);
        Task<List<Cadre>> GetCadresAsync();
        Task<List<OfficeEmp>> GetOfficesEmpAsync(int? districtId = null);
        Task<List<Region>> GetRegionsAsync();

        Task<District> AddDistrictAsync(District district);
        Task<Taluka> AddTalukaAsync(Taluka taluka);
        Task<City> AddCityAsync(City city);
        Task<Office> AddOfficeAsync(Office office);
        Task<Cadre> AddCadreAsync(Cadre cadre);
        Task<OfficeEmp> AddOfficeEmpAsync(OfficeEmp officeEmp);
        Task<Region> AddRegionAsync(Region region);
        Task AssignDistrictRegionAsync(int districtId, int? regionId);
    }

    public class MasterRepository : IMasterRepository
    {
        private readonly ApplicationDbContext _context;
        public MasterRepository(ApplicationDbContext context) { _context = context; }

        public async Task<List<District>> GetDistrictsAsync() =>
            await _context.Districts.AsNoTracking().OrderBy(d => d.DistrictName).ToListAsync();

        public async Task<List<Taluka>> GetTalukasAsync(int? districtId = null)
        {
            var query = _context.Talukas.AsNoTracking().AsQueryable();
            if (districtId.HasValue) query = query.Where(t => t.DistrictId == districtId.Value);
            return await query.OrderBy(t => t.TalukaName).ToListAsync();
        }

        public async Task<List<City>> GetCitiesAsync(int? talukaId = null)
        {
            var query = _context.Cities.AsNoTracking().AsQueryable();
            if (talukaId.HasValue) query = query.Where(c => c.TalukaId == talukaId.Value);
            return await query.OrderBy(c => c.CityName).ToListAsync();
        }

        public async Task<List<Office>> GetOfficesAsync(int? districtId = null)
        {
            var query = _context.Offices.AsNoTracking().AsQueryable();
            if (districtId.HasValue) query = query.Where(o => o.DistrictId == districtId.Value);
            return await query.OrderBy(o => o.OfficeName).ToListAsync();
        }

        public async Task<List<Cadre>> GetCadresAsync() =>
            await _context.Cadres.AsNoTracking().OrderBy(c => c.CadreName).ToListAsync();

        public async Task<List<Region>> GetRegionsAsync() =>
            await _context.Regions.AsNoTracking().OrderBy(r => r.RegionName).ToListAsync();

        public async Task<List<OfficeEmp>> GetOfficesEmpAsync(int? districtId = null)
        {
            var query = _context.OfficeEmps.AsNoTracking().AsQueryable();
            if (districtId.HasValue) query = query.Where(o => o.DistrictId == districtId.Value);
            return await query.OrderBy(o => o.OfficeName).ToListAsync();
        }

        public async Task<District> AddDistrictAsync(District district)
        {
            _context.Districts.Add(district);
            await _context.SaveChangesAsync();
            return district;
        }

        public async Task<Taluka> AddTalukaAsync(Taluka taluka)
        {
            _context.Talukas.Add(taluka);
            await _context.SaveChangesAsync();
            return taluka;
        }

        public async Task<City> AddCityAsync(City city)
        {
            _context.Cities.Add(city);
            await _context.SaveChangesAsync();
            return city;
        }

        public async Task<Office> AddOfficeAsync(Office office)
        {
            _context.Offices.Add(office);
            await _context.SaveChangesAsync();
            return office;
        }

        public async Task<Cadre> AddCadreAsync(Cadre cadre)
        {
            _context.Cadres.Add(cadre);
            await _context.SaveChangesAsync();
            return cadre;
        }

        public async Task<OfficeEmp> AddOfficeEmpAsync(OfficeEmp officeEmp)
        {
            _context.OfficeEmps.Add(officeEmp);
            await _context.SaveChangesAsync();
            return officeEmp;
        }

        public async Task<Region> AddRegionAsync(Region region)
        {
            _context.Regions.Add(region);
            await _context.SaveChangesAsync();
            return region;
        }

        public async Task AssignDistrictRegionAsync(int districtId, int? regionId)
        {
            var district = await _context.Districts.FindAsync(districtId);
            if (district == null) return;
            district.RegionId = regionId;
            await _context.SaveChangesAsync();
        }
    }
}
