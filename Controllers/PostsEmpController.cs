using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TMS.Web.DTOs;
using TMS.Web.Models;
using TMS.Web.Repositories;

namespace TMS.Web.Controllers
{
    [Authorize]
    public class PostsEmpController : Controller
    {
        private readonly IPostEmpRepository _postEmpRepository;
        private readonly IMasterRepository _masterRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IAuditLogRepository _auditLog;

        public PostsEmpController(
            IPostEmpRepository postEmpRepository,
            IMasterRepository masterRepository,
            IEmployeeRepository employeeRepository,
            IAuditLogRepository auditLog)
        {
            _postEmpRepository = postEmpRepository;
            _masterRepository = masterRepository;
            _employeeRepository = employeeRepository;
            _auditLog = auditLog;
        }

        public async Task<IActionResult> Index([FromQuery] PostEmpFilterDto filter)
        {
            var result = await _postEmpRepository.SearchAsync(filter);
            ViewBag.Filter = filter;
            ViewBag.Districts = await _masterRepository.GetDistrictsAsync();
            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdowns();
            return View(new PostEmpFormDto { CurrentStatus = PostStatus.Vacant });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PostEmpFormDto form)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(form);
            }

            var post = new PostEmp
            {
                Designation = form.Designation,
                ClassType = form.ClassType,
                DistrictId = form.DistrictId,
                TalukaId = form.TalukaId,
                CityId = form.CityId,
                OfficeEmpId = form.OfficeEmpId,
                PostType = form.PostType,
                CurrentStatus = form.CurrentStatus,
                OccupiedByEmployeeId = form.CurrentStatus == PostStatus.Filled ? form.OccupiedByEmployeeId : null,
                OccupiedSince = form.CurrentStatus == PostStatus.Filled ? (form.OccupiedSince ?? DateTime.UtcNow) : null,
                IsDeputation = form.IsDeputation,
                IsLoanService = form.IsLoanService
            };

            await _postEmpRepository.AddAsync(post);
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Create", "PostEmp", post.PostEmpId.ToString());

            TempData["Success"] = "Post (Emp) added successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var post = await _postEmpRepository.GetByIdAsync(id);
            if (post == null) return NotFound();

            await PopulateDropdowns();
            return View(new PostEmpFormDto
            {
                PostEmpId = post.PostEmpId,
                Designation = post.Designation,
                ClassType = post.ClassType,
                DistrictId = post.DistrictId,
                TalukaId = post.TalukaId,
                CityId = post.CityId,
                OfficeEmpId = post.OfficeEmpId,
                PostType = post.PostType,
                CurrentStatus = post.CurrentStatus,
                OccupiedByEmployeeId = post.OccupiedByEmployeeId,
                OccupiedSince = post.OccupiedSince,
                IsDeputation = post.IsDeputation,
                IsLoanService = post.IsLoanService
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(PostEmpFormDto form)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(form);
            }

            var post = await _postEmpRepository.GetByIdAsync(form.PostEmpId);
            if (post == null) return NotFound();

            var previousOccupantId = post.OccupiedByEmployeeId;
            var newOccupantId = form.CurrentStatus == PostStatus.Filled ? form.OccupiedByEmployeeId : null;

            post.Designation = form.Designation;
            post.ClassType = form.ClassType;
            post.DistrictId = form.DistrictId;
            post.TalukaId = form.TalukaId;
            post.CityId = form.CityId;
            post.OfficeEmpId = form.OfficeEmpId;
            post.PostType = form.PostType;
            post.CurrentStatus = form.CurrentStatus;
            post.OccupiedByEmployeeId = newOccupantId;
            post.OccupiedSince = form.CurrentStatus == PostStatus.Filled ? (form.OccupiedSince ?? (previousOccupantId != newOccupantId ? DateTime.UtcNow : post.OccupiedSince)) : null;
            post.IsDeputation = form.IsDeputation;
            post.IsLoanService = form.IsLoanService;

            await _postEmpRepository.UpdateAsync(post);

            if (previousOccupantId != newOccupantId)
            {
                if (previousOccupantId.HasValue)
                    await _employeeRepository.SetCurrentPostAsync(previousOccupantId.Value, null);
                // Note: PostEmp occupancy does not set Employee.CurrentPostId to this PostEmp,
                // since Employee.CurrentPostId is a foreign key into the Post table, not PostEmp.
            }

            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Update", "PostEmp", post.PostEmpId.ToString());

            TempData["Success"] = "Post (Emp) updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _postEmpRepository.DeleteAsync(id);
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Delete", "PostEmp", id.ToString());

            TempData["Success"] = "Post (Emp) deleted.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateDropdowns()
        {
            ViewBag.Districts = await _masterRepository.GetDistrictsAsync();
            ViewBag.Talukas = await _masterRepository.GetTalukasAsync();
            ViewBag.Cities = await _masterRepository.GetCitiesAsync();
            ViewBag.OfficesEmp = await _masterRepository.GetOfficesEmpAsync();
            var employees = await _employeeRepository.SearchAsync(new EmployeeFilterDto { PageSize = int.MaxValue });
            ViewBag.Employees = employees.Items;
        }
    }
}
