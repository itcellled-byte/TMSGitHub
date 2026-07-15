using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TMS.Web.Models;
using TMS.Web.Repositories;

namespace TMS.Web.Controllers
{
    [Authorize]
    public class MastersController : Controller
    {
        private readonly IMasterRepository _masterRepository;
        private readonly IAuditLogRepository _auditLog;

        public MastersController(IMasterRepository masterRepository, IAuditLogRepository auditLog)
        {
            _masterRepository = masterRepository;
            _auditLog = auditLog;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Districts = await _masterRepository.GetDistrictsAsync();
            ViewBag.Talukas = await _masterRepository.GetTalukasAsync();
            ViewBag.Cities = await _masterRepository.GetCitiesAsync();
            ViewBag.Offices = await _masterRepository.GetOfficesAsync();
            ViewBag.Cadres = await _masterRepository.GetCadresAsync();
            ViewBag.OfficesEmp = await _masterRepository.GetOfficesEmpAsync();
            ViewBag.Regions = await _masterRepository.GetRegionsAsync();
            return View();
        }

        // ---- AJAX cascading lookups (District -> Taluka -> City -> Office) ----
        [HttpGet]
        public async Task<IActionResult> GetTalukas(int districtId) =>
            Json(await _masterRepository.GetTalukasAsync(districtId));

        [HttpGet]
        public async Task<IActionResult> GetCities(int talukaId) =>
            Json(await _masterRepository.GetCitiesAsync(talukaId));

        [HttpGet]
        public async Task<IActionResult> GetOffices(int districtId) =>
            Json(await _masterRepository.GetOfficesAsync(districtId));

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddDistrict(string districtName)
        {
            if (string.IsNullOrWhiteSpace(districtName))
                return BadRequest("District name is required.");

            var district = await _masterRepository.AddDistrictAsync(new District { DistrictName = districtName.Trim() });
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Create", "District", district.DistrictId.ToString());
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTaluka(int districtId, string talukaName)
        {
            if (string.IsNullOrWhiteSpace(talukaName))
                return BadRequest("Taluka name is required.");

            var taluka = await _masterRepository.AddTalukaAsync(new Taluka { DistrictId = districtId, TalukaName = talukaName.Trim() });
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Create", "Taluka", taluka.TalukaId.ToString());
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCity(int districtId, int talukaId, string cityName)
        {
            if (string.IsNullOrWhiteSpace(cityName))
                return BadRequest("City name is required.");

            var city = await _masterRepository.AddCityAsync(new City { DistrictId = districtId, TalukaId = talukaId, CityName = cityName.Trim() });
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Create", "City", city.CityId.ToString());
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddOffice(string officeName, OfficeType officeType, int districtId, int talukaId, int cityId)
        {
            if (string.IsNullOrWhiteSpace(officeName))
                return BadRequest("Office name is required.");

            var office = await _masterRepository.AddOfficeAsync(new Office
            {
                OfficeName = officeName.Trim(),
                OfficeType = officeType,
                DistrictId = districtId,
                TalukaId = talukaId,
                CityId = cityId
            });
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Create", "Office", office.OfficeId.ToString());
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCadre(string cadreName)
        {
            if (string.IsNullOrWhiteSpace(cadreName))
                return BadRequest("Cadre name is required.");

            var cadre = await _masterRepository.AddCadreAsync(new Cadre { CadreName = cadreName.Trim() });
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Create", "Cadre", cadre.CadreId.ToString());
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddOfficeEmp(string officeName, int districtId, int talukaId, int cityId)
        {
            if (string.IsNullOrWhiteSpace(officeName))
                return BadRequest("Office name is required.");

            var office = await _masterRepository.AddOfficeEmpAsync(new OfficeEmp
            {
                OfficeName = officeName.Trim(),
                DistrictId = districtId,
                TalukaId = talukaId,
                CityId = cityId
            });
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Create", "OfficeEmp", office.OfficeEmpId.ToString());
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRegion(string regionName)
        {
            if (string.IsNullOrWhiteSpace(regionName))
                return BadRequest("Region name is required.");

            var region = await _masterRepository.AddRegionAsync(new Region { RegionName = regionName.Trim() });
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Create", "Region", region.RegionId.ToString());
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Assigns (or clears, if regionId is 0/blank) a district's region.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignDistrictRegion(int districtId, int? regionId)
        {
            await _masterRepository.AssignDistrictRegionAsync(districtId, regionId.HasValue && regionId.Value > 0 ? regionId : null);
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Update", "District", districtId.ToString());
            return RedirectToAction(nameof(Index));
        }
    }
}
