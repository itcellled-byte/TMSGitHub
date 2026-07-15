using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TMS.Web.Models;
using TMS.Web.Repositories;

namespace TMS.Web.Controllers
{
    [Authorize]
    public class TransferApplicationsController : Controller
    {
        private readonly ITransferApplicationRepository _applicationRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IMasterRepository _masterRepository;
        private readonly IAuditLogRepository _auditLog;

        public TransferApplicationsController(
            ITransferApplicationRepository applicationRepository,
            IEmployeeRepository employeeRepository,
            IMasterRepository masterRepository,
            IAuditLogRepository auditLog)
        {
            _applicationRepository = applicationRepository;
            _employeeRepository = employeeRepository;
            _masterRepository = masterRepository;
            _auditLog = auditLog;
        }

        public async Task<IActionResult> Index()
        {
            var applications = await _applicationRepository.GetAllAsync();
            return View(applications);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateEmployees();
            return View(new TransferApplication { ApplicationDate = DateTime.Today });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TransferApplication model)
        {
            if (model.PreferredOfficeIds.Count > 3)
                ModelState.AddModelError("", "You can choose at most 3 preferred offices.");

            if (!ModelState.IsValid) { await PopulateEmployees(); return View(model); }

            model.Status = ApplicationStatus.Draft;
            await _applicationRepository.AddAsync(model);
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Create", "TransferApplication", model.ApplicationId.ToString());

            TempData["Success"] = "Transfer application created.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var application = await _applicationRepository.GetByIdAsync(id);
            if (application == null) return NotFound();
            ViewBag.Offices = await _masterRepository.GetOfficesAsync();
            return View(application);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var application = await _applicationRepository.GetByIdAsync(id);
            if (application == null) return NotFound();
            await PopulateEmployees();
            return View(application);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TransferApplication model)
        {
            if (model.PreferredOfficeIds.Count > 3)
                ModelState.AddModelError("", "You can choose at most 3 preferred offices.");

            if (!ModelState.IsValid) { await PopulateEmployees(); return View(model); }

            await _applicationRepository.UpdateAsync(model);
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Update", "TransferApplication", model.ApplicationId.ToString());

            TempData["Success"] = "Transfer application updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _applicationRepository.DeleteAsync(id);
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Delete", "TransferApplication", id.ToString());

            TempData["Success"] = "Transfer application deleted.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateEmployees()
        {
            var employees = await _employeeRepository.SearchAsync(new DTOs.EmployeeFilterDto { PageSize = int.MaxValue });
            ViewBag.Employees = employees.Items;
            ViewBag.Offices = await _masterRepository.GetOfficesAsync();
        }
    }
}
