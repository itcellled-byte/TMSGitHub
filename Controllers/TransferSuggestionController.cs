using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TMS.Web.DTOs;
using TMS.Web.Repositories;
using TMS.Web.Services;

namespace TMS.Web.Controllers
{
    [Authorize]
    public class TransferSuggestionController : Controller
    {
        private readonly ITransferSuggestionService _suggestionService;
        private readonly IMasterRepository _masterRepository;

        public TransferSuggestionController(ITransferSuggestionService suggestionService, IMasterRepository masterRepository)
        {
            _suggestionService = suggestionService;
            _masterRepository = masterRepository;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.Districts = await _masterRepository.GetDistrictsAsync();
            ViewBag.Cadres = await _masterRepository.GetCadresAsync();
            return View();
        }

        [HttpPost]
        public async Task<ActionResult<SuggestionResultDto>> Suggest([FromBody] TransferSuggestionRequest request)
        {
            var result = await _suggestionService.GetSuggestionsAsync(request);
            return Ok(result);
        }

        /// <summary>Read-only rule check (class match / years-at-post / retired). Does not
        /// write anywhere -- used before a card can be dropped onto a post.</summary>
        [HttpPost]
        public async Task<ActionResult<AllocationValidationResult>> Validate([FromBody] AllocationValidationRequest request)
        {
            var result = await _suggestionService.ValidateAllocationAsync(request);
            return Ok(result);
        }

        /// <summary>Loads this user's previously saved draft for the given named session
        /// (if any) so it survives a page refresh or a return visit. Reads only the staging
        /// table.</summary>
        [HttpGet]
        public async Task<ActionResult<List<DraftMappingDto>>> GetDraft(string sessionName = "Default")
        {
            var userId = User.Identity?.Name ?? "";
            var result = await _suggestionService.GetSavedDraftAsync(userId, sessionName);
            return Ok(result);
        }

        /// <summary>Persists the currently-shown session mappings table to the staging
        /// table, under the given session name. This is the only action that writes
        /// anything to a database as a result of the drag-and-drop screen -- and it writes
        /// to the staging table only, never to Employees or Posts.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveDraft([FromBody] SaveDraftRequest request, string sessionName = "Default")
        {
            var userId = User.Identity?.Name ?? "";
            await _suggestionService.SaveDraftAsync(userId, sessionName, request.Mappings);
            return Ok(new { success = true });
        }

        [HttpGet]
        public async Task<ActionResult<SessionSettingsDto?>> GetSessionSettings(string sessionName = "Default")
        {
            var userId = User.Identity?.Name ?? "";
            var result = await _suggestionService.GetSessionSettingsAsync(userId, sessionName);
            return Ok(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSessionSettings([FromBody] SessionSettingsDto settings, string sessionName = "Default")
        {
            var userId = User.Identity?.Name ?? "";
            await _suggestionService.SaveSessionSettingsAsync(userId, sessionName, settings);
            return Ok(new { success = true });
        }

        /// <summary>Every session name this user has ever saved a draft or settings under,
        /// most-recently-updated first. Powers the session picker ("Multiple Session").</summary>
        [HttpGet]
        public async Task<ActionResult<List<string>>> GetSessionNames()
        {
            var userId = User.Identity?.Name ?? "";
            var result = await _suggestionService.GetSessionNamesAsync(userId);
            return Ok(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSession(string sessionName)
        {
            var userId = User.Identity?.Name ?? "";
            await _suggestionService.DeleteSessionAsync(userId, sessionName);
            return Ok(new { success = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearDraft(string sessionName = "Default")
        {
            var userId = User.Identity?.Name ?? "";
            await _suggestionService.ClearDraftAsync(userId, sessionName);
            return Ok(new { success = true });
        }

        /// <summary>The only endpoint in this controller that changes the real Employee/Post
        /// tables. Applies the saved draft for the given session, row by row, re-validating
        /// each against current real data before writing it.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult<CommitDraftResult>> CommitDraft(string sessionName = "Default")
        {
            var userId = User.Identity?.Name ?? "";
            var result = await _suggestionService.CommitDraftAsync(userId, userId, sessionName);
            if (!result.Success && result.CommittedCount == 0) return BadRequest(result);
            return Ok(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetEmployeeDetails(int employeeId)
        {
            var employee = await _suggestionService
                .GetEmployeeBasicDetailsAsync(employeeId);

            if (employee == null)
                return NotFound();

            return Json(employee);
        }
    }
}
