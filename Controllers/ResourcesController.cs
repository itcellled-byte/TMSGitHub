using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TMS.Web.DTOs;
using TMS.Web.Models;
using TMS.Web.Repositories;
using TMS.Web.Services;

namespace TMS.Web.Controllers
{
    [Authorize]
    public class ResourcesController : Controller
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IMasterRepository _masterRepository;
        private readonly IExcelService _excelService;
        private readonly IAuditLogRepository _auditLog;

        public ResourcesController(
            IEmployeeRepository employeeRepository,
            IMasterRepository masterRepository,
            IExcelService excelService,
            IAuditLogRepository auditLog)
        {
            _employeeRepository = employeeRepository;
            _masterRepository = masterRepository;
            _excelService = excelService;
            _auditLog = auditLog;
        }

        public async Task<IActionResult> Index([FromQuery] EmployeeFilterDto filter)
        {
            var result = await _employeeRepository.SearchAsync(filter);
            ViewBag.Filter = filter;
            ViewBag.Districts = await _masterRepository.GetDistrictsAsync();
            ViewBag.Talukas = await _masterRepository.GetTalukasAsync();
            ViewBag.Cadres = await _masterRepository.GetCadresAsync();
            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdowns();
            return View(new EmployeeFormDto { DateOfBirth = DateTime.Today.AddYears(-30), DateOfAppointmentAtPresentPost = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EmployeeFormDto form)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(form);
            }

            var employee = new Employee
            {
                EmployeeName = form.EmployeeName,
                Gender = form.Gender,
                ClassType = form.ClassType,
                Designation = form.Designation,
                CurrentPostId = form.CurrentPostId ,
                CurrentOfficeId = form.CurrentOfficeId ?? 0,
                DistrictId = form.DistrictId,
                //TalukaId = form.TalukaId??0,
                //CityId = form.CityId?? 0,
                CadreId = form.CadreId,
                DateOfBirth = form.DateOfBirth,
                DateOfAppointmentAtPresentPost = form.DateOfAppointmentAtPresentPost,
                NativeDistrictId = form.NativeDistrictId,
                NativeTalukaId = form.NativeTalukaId,
                MobileNumber = form.MobileNumber,
                EmailAddress = form.EmailAddress,
                EmploymentStatus = form.EmploymentStatus
            };



            if (form.CadreId == 1) // emp
            {

                employee.CurrentOfficeId = null;
                employee.CurrentOfficeEmpId = form.CurrentOfficeEmpId;

            }
            else // tr
            {
                employee.CurrentOfficeId = form.CurrentOfficeId;
                employee.CurrentOfficeEmpId = null;
            }
            Console.WriteLine($"CurrentOfficeId = {employee.CurrentOfficeId}");
            await _employeeRepository.AddAsync(employee);
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Create", "Employee", employee.EmployeeId.ToString());

            TempData["Success"] = "Employee added successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var employee = await _employeeRepository.GetByIdAsync(id);
            if (employee == null) return NotFound();

            await PopulateDropdowns();
            return View(new EmployeeFormDto
            {
                EmployeeId = employee.EmployeeId,
                EmployeeName = employee.EmployeeName,
                Gender = employee.Gender,
                ClassType = employee.ClassType,
                Designation = employee.Designation,
                CurrentPostId = employee.CurrentPostId,
                CurrentOfficeId = employee.CurrentOfficeId,
                DistrictId = employee.DistrictId,
                //TalukaId = employee.TalukaId,
                //CityId = employee.CityId,
                CadreId = employee.CadreId,
                DateOfBirth = employee.DateOfBirth,
                DateOfAppointmentAtPresentPost = employee.DateOfAppointmentAtPresentPost,
                NativeDistrictId = employee.NativeDistrictId,
                NativeTalukaId = employee.NativeTalukaId,
                MobileNumber = employee.MobileNumber,
                EmailAddress = employee.EmailAddress,
                EmploymentStatus = employee.EmploymentStatus
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EmployeeFormDto form)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(form);
            }

            var employee = await _employeeRepository.GetByIdAsync(form.EmployeeId);
            if (employee == null) return NotFound();

            employee.EmployeeName = form.EmployeeName;
            employee.Gender = form.Gender;
            employee.ClassType = form.ClassType;
            employee.Designation = form.Designation;
            employee.CurrentPostId = form.CurrentPostId;
          
            if (form.CadreId == 1)      // emp
            {
                employee.CurrentOfficeId = null;
                employee.CurrentOfficeEmpId = form.CurrentOfficeEmpId; 
            }
            else                        // tr
            {
                employee.CurrentOfficeId = form.CurrentOfficeId;
                employee.CurrentOfficeEmpId = null;
            }

            employee.DistrictId = form.DistrictId;
            //employee.TalukaId = form.TalukaId ?? 0;
            //employee.CityId = form.CityId ?? 0;
            employee.CadreId = form.CadreId;
            employee.DateOfBirth = form.DateOfBirth;
            employee.DateOfAppointmentAtPresentPost = form.DateOfAppointmentAtPresentPost;
            employee.NativeDistrictId = form.NativeDistrictId;
            employee.NativeTalukaId = form.NativeTalukaId;
            employee.MobileNumber = form.MobileNumber;
            employee.EmailAddress = form.EmailAddress; /*employee.CurrentOfficeId = form.CurrentOfficeId ?? 0;*/
            employee.EmploymentStatus = form.EmploymentStatus;

            await _employeeRepository.UpdateAsync(employee);
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Update", "Employee", employee.EmployeeId.ToString());

            TempData["Success"] = "Employee updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _employeeRepository.DeleteAsync(id);
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Delete", "Employee", id.ToString());

            TempData["Success"] = "Employee deleted.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel([FromQuery] EmployeeFilterDto filter)
        {
            var employees = await _employeeRepository.GetAllForExportAsync(filter);
            var fileBytes = _excelService.ExportEmployees(employees);
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Employees.xlsx");
        }

        [HttpGet]
        public IActionResult Import() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Import(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                ModelState.AddModelError("", "Please choose a file to import.");
                return View();
            }

            using var stream = file.OpenReadStream();
            var rows = _excelService.ParseEmployeeImport(stream);

            var districts = await _masterRepository.GetDistrictsAsync();
            var cadres = await _masterRepository.GetCadresAsync();
            var defaultCadreId = cadres.FirstOrDefault()?.CadreId ?? 0;
            int imported = 0;
            var errors = new List<string>();

            foreach (var row in rows)
            {
                if (row.ValidationErrors.Count > 0) { errors.AddRange(row.ValidationErrors); continue; }

                var district = districts.FirstOrDefault(d => d.DistrictName.Equals(row.District, StringComparison.OrdinalIgnoreCase));
                if (district == null) { errors.Add($"Unknown district '{row.District}' for {row.EmployeeName}."); continue; }

                var classType = row.ClassType.Replace("-", "") == "Class1" ? ClassType.Class1 : ClassType.Class2;

                await _employeeRepository.AddAsync(new Employee
                {
                    EmployeeName = row.EmployeeName,
                    Gender = row.Gender,
                    ClassType = classType,
                    Designation = row.Designation,
                    DistrictId = district.DistrictId,
                    CadreId = defaultCadreId,
                    DateOfBirth = row.DateOfBirth,
                    DateOfAppointmentAtPresentPost = row.DateOfAppointment,
                    MobileNumber = row.MobileNumber,
                    EmailAddress = row.EmailAddress,
                    EmploymentStatus = EmploymentStatus.Active
                });
                imported++;
            }

            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Import", "Employee", "bulk", $"{imported} row(s) imported, {errors.Count} error(s).");

            TempData["Success"] = $"{imported} employee(s) imported.";
            if (errors.Count > 0) TempData["ImportErrors"] = string.Join("; ", errors.Take(10));

            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdowns()
        {
            ViewBag.Districts = await _masterRepository.GetDistrictsAsync();
            ViewBag.Talukas = await _masterRepository.GetTalukasAsync();
            ViewBag.Cadres = await _masterRepository.GetCadresAsync();
            ViewBag.Offices = await _masterRepository.GetOfficesAsync();
 
            ViewBag.OfficeEmps = await _masterRepository.GetOfficesEmpAsync();
        }
    }
}
