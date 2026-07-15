using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TMS.Web.DTOs;
using TMS.Web.Models;
using TMS.Web.Repositories;
using TMS.Web.Services;

namespace TMS.Web.Controllers
{
    [Authorize]
    public class PostsController : Controller
    {
        private readonly IPostRepository _postRepository;
        private readonly IMasterRepository _masterRepository;
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IExcelService _excelService;
        private readonly IAuditLogRepository _auditLog;

        public PostsController(
            IPostRepository postRepository,
            IMasterRepository masterRepository,
            IEmployeeRepository employeeRepository,
            IExcelService excelService,
            IAuditLogRepository auditLog)
        {
            _postRepository = postRepository;
            _masterRepository = masterRepository;
            _employeeRepository = employeeRepository;
            _excelService = excelService;
            _auditLog = auditLog;
        }

        public async Task<IActionResult> Index([FromQuery] PostFilterDto filter)
        {
            var result = await _postRepository.SearchAsync(filter);
            ViewBag.Filter = filter;
            ViewBag.Districts = await _masterRepository.GetDistrictsAsync();
            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateDropdowns();
            return View(new PostFormDto { CurrentStatus = PostStatus.Vacant });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PostFormDto form)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(form);
            }

            var post = new Post
            {
                Designation = form.Designation,
                ClassType = form.ClassType,
                DistrictId = form.DistrictId,
                TalukaId = form.TalukaId,
                CityId = form.CityId,
                OfficeId = form.OfficeId,
                PostType = form.PostType,
                CurrentStatus = form.CurrentStatus,
                OccupiedByEmployeeId = form.CurrentStatus == PostStatus.Filled ? form.OccupiedByEmployeeId : null,
                OccupiedSince = form.CurrentStatus == PostStatus.Filled ? (form.OccupiedSince ?? DateTime.UtcNow) : null,
                IsDeputation = form.IsDeputation,
                IsLoanService = form.IsLoanService,
                //IsDDO = form.IsDDO,
                //IsMahilaITI = form.IsMahilaITI,
                //IsNodalITI = form.IsNodalITI,
                //IsPhITI = form.IsPhITI,
                //SanctionedSeats = form.SanctionedSeats,
                //Projects = form.Projects
            };

            await _postRepository.AddAsync(post);

            if (post.OccupiedByEmployeeId.HasValue)
                await _employeeRepository.SetCurrentPostAsync(post.OccupiedByEmployeeId.Value, post.PostId, DateTime.UtcNow.Date);

            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Create", "Post", post.PostId.ToString());

            TempData["Success"] = "Post added successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var post = await _postRepository.GetByIdAsync(id);
            if (post == null) return NotFound();

            await PopulateDropdowns();
            return View(new PostFormDto
            {
                PostId = post.PostId,
                Designation = post.Designation,
                ClassType = post.ClassType,
                DistrictId = post.DistrictId,
                TalukaId = post.TalukaId,
                CityId = post.CityId,
                OfficeId = post.OfficeId,
                PostType = post.PostType,
                CurrentStatus = post.CurrentStatus,
                OccupiedByEmployeeId = post.OccupiedByEmployeeId,
                OccupiedSince = post.OccupiedSince,
                IsDeputation = post.IsDeputation,
                IsLoanService = post.IsLoanService,
                //IsDDO = post.IsDDO,
                //IsMahilaITI = post.IsMahilaITI,
                //IsNodalITI = post.IsNodalITI,
                //IsPhITI = post.IsPhITI,
                //SanctionedSeats = post.SanctionedSeats,
                //Projects = post.Projects
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(PostFormDto form)
        {
            if (!ModelState.IsValid)
            {
                await PopulateDropdowns();
                return View(form);
            }

            var post = await _postRepository.GetByIdAsync(form.PostId);
            if (post == null) return NotFound();

            var previousOccupantId = post.OccupiedByEmployeeId;
            var newOccupantId = form.CurrentStatus == PostStatus.Filled ? form.OccupiedByEmployeeId : null;

            post.Designation = form.Designation;
            post.ClassType = form.ClassType;
            post.DistrictId = form.DistrictId;
            post.TalukaId = form.TalukaId;
            post.CityId = form.CityId;
            post.OfficeId = form.OfficeId;
            post.PostType = form.PostType;
            post.CurrentStatus = form.CurrentStatus;
            post.OccupiedByEmployeeId = newOccupantId;
            post.OccupiedSince = form.CurrentStatus == PostStatus.Filled ? (form.OccupiedSince ?? (previousOccupantId != newOccupantId ? DateTime.UtcNow : post.OccupiedSince)) : null;
            post.IsDeputation = form.IsDeputation;
            post.IsLoanService = form.IsLoanService;
            //post.IsDDO = form.IsDDO;
            //post.IsMahilaITI = form.IsMahilaITI;
            //post.IsNodalITI = form.IsNodalITI;
            //post.IsPhITI = form.IsPhITI;
            //post.SanctionedSeats = form.SanctionedSeats;
            //post.Projects = form.Projects;

            await _postRepository.UpdateAsync(post);

            // Keep Employee.CurrentPostId in sync with whatever was just set here directly,
            // since this screen edits occupancy outside the Transfer Suggestion staging flow.
            if (previousOccupantId != newOccupantId)
            {
                if (previousOccupantId.HasValue)
                    await _employeeRepository.SetCurrentPostAsync(previousOccupantId.Value, null);
                if (newOccupantId.HasValue)
                    await _employeeRepository.SetCurrentPostAsync(newOccupantId.Value, post.PostId, DateTime.UtcNow.Date);
            }

            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Update", "Post", post.PostId.ToString());

            TempData["Success"] = "Post updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RevokeAdditionalCharge(int postId)
        {
            await _postRepository.RevokeAdditionalChargeAsync(postId);
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "RevokeAdditionalCharge", "Post", postId.ToString());

            TempData["Success"] = "Additional charge revoked.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _postRepository.DeleteAsync(id);
            await _auditLog.LogAsync(User.Identity?.Name ?? "", User.Identity?.Name ?? "", "Delete", "Post", id.ToString());

            TempData["Success"] = "Post deleted.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel([FromQuery] PostFilterDto filter)
        {
            var posts = await _postRepository.GetAllForExportAsync(filter);
            var fileBytes = _excelService.ExportPosts(posts);
            return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Posts.xlsx");
        }

        private async Task PopulateDropdowns()
        {
            ViewBag.Districts = await _masterRepository.GetDistrictsAsync();
            ViewBag.Talukas = await _masterRepository.GetTalukasAsync();
            ViewBag.Cities = await _masterRepository.GetCitiesAsync();
            ViewBag.Offices = await _masterRepository.GetOfficesAsync();
            var employees = await _employeeRepository.SearchAsync(new EmployeeFilterDto { PageSize = int.MaxValue });
            ViewBag.Employees = employees.Items;
        }
    }
}
