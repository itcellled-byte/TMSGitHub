using TMS.Web.DTOs;
using TMS.Web.Models;
using TMS.Web.Repositories;

namespace TMS.Web.Services
{
    public interface ITransferSuggestionService
    {
        Task<SuggestionResultDto> GetSuggestionsAsync(TransferSuggestionRequest request);
        Task<AllocationValidationResult> ValidateAllocationAsync(AllocationValidationRequest request);

        // ---- Draft/staging flow: none of these touch Employee/Post tables ----
        Task<List<DraftMappingDto>> GetSavedDraftAsync(string userId, string sessionName);
        Task SaveDraftAsync(string userId, string sessionName, List<DraftMappingDto> mappings);
        Task ClearDraftAsync(string userId, string sessionName);

        // ---- Session settings: wizard inputs + display filters, so a session can resume ----
        Task<SessionSettingsDto?> GetSessionSettingsAsync(string userId, string sessionName);
        Task SaveSessionSettingsAsync(string userId, string sessionName, SessionSettingsDto settings);

        // ---- Multiple named sessions per user ----
        Task<List<string>> GetSessionNamesAsync(string userId);
        Task DeleteSessionAsync(string userId, string sessionName);

        // ---- The only method that writes to the real Employee/Post tables ----
        Task<CommitDraftResult> CommitDraftAsync(string userId, string userName, string sessionName);
        Task<EmployeeDetailsDto?> GetEmployeeBasicDetailsAsync(int employeeId);
 
    }

    /// <summary>
    /// Implements the Transfer Suggestion module business rules:
    ///   Step 1: Post type scope (Vacant / Filled / Both)
    ///   Step 2: Class mapping (Class-1 -> Class-1 posts only, Class-2 -> Class-2 posts only)
    ///   Step 3: Eligibility rules (min. years at posting, transfer application on file)
    /// Also backs the drag-and-drop allocation validation and commit, with audit logging.
    /// </summary>
    public class TransferSuggestionService : ITransferSuggestionService
    {
        private readonly IEmployeeRepository _employeeRepository;
        private readonly IPostRepository _postRepository;
        private readonly ITransferApplicationRepository _applicationRepository;
        private readonly IMasterDataResolver _masterData;
        private readonly IMasterRepository _masterRepository;
        private readonly IAuditLogRepository _auditLog;
        private readonly ITransferDraftRepository _draftRepository;
        private readonly ITransferSuggestionSessionRepository _sessionRepository;



        public TransferSuggestionService(
            IEmployeeRepository employeeRepository,
            IPostRepository postRepository,
            ITransferApplicationRepository applicationRepository,
            IMasterDataResolver masterData,
            IMasterRepository masterRepository,
            IAuditLogRepository auditLog,
            ITransferDraftRepository draftRepository,
            ITransferSuggestionSessionRepository sessionRepository)
        {
            _employeeRepository = employeeRepository;
            _postRepository = postRepository;
            _applicationRepository = applicationRepository;
            _masterData = masterData;
            _masterRepository = masterRepository;
            _auditLog = auditLog;
            _draftRepository = draftRepository;
            _sessionRepository = sessionRepository;
        }

        public async Task<SuggestionResultDto> GetSuggestionsAsync(TransferSuggestionRequest request)
        {
            var result = new SuggestionResultDto();

            // No location or post-type scoping here on purpose — District and Post Type
            // are applied client-side as display filters (see Views/TransferSuggestion/Index),
            // so switching them never re-triggers generation or disturbs staged mappings.
            // Cadre IS a generate-time input (like Class Type) since it changes which
            // employees/posts are even in scope, not just how they're displayed.
            var employees = await _employeeRepository.GetByClassAsync(request.ClassType, cadreId: request.CadreId);
            var posts = await _postRepository.GetBySelectionAsync(PostSelectionMode.Both, request.ClassType);

            // District -> Region lookup, built once per call so Region can be attached to
            // every employee/post without extra per-row queries or repository changes.
            var districts = await _masterRepository.GetDistrictsAsync();
            var regions = await _masterRepository.GetRegionsAsync();
            var regionNameById = regions.ToDictionary(r => r.RegionId, r => r.RegionName);
            var districtRegionId = districts.ToDictionary(d => d.DistrictId, d => d.RegionId);
            (int? RegionId, string? RegionName) RegionFor(int districtId)
            {
                if (!districtRegionId.TryGetValue(districtId, out var regionId) || !regionId.HasValue) return (null, null);
                return (regionId, regionNameById.TryGetValue(regionId.Value, out var name) ? name : null);
            }

            foreach (var post in posts)
            {
                int? yearsAtPost = null;
                if (post.CurrentStatus == PostStatus.Filled && post.OccupiedSince.HasValue)
                {
                    var today = DateTime.Today;
                    var years = today.Year - post.OccupiedSince.Value.Year;
                    if (post.OccupiedSince.Value.AddYears(years) > today) years--;
                    yearsAtPost = Math.Max(years, 0);
                }
                var postRegion = RegionFor(post.DistrictId);

                result.AvailablePosts.Add(new PostSuggestionDto
                {
                    PostId = post.PostId,
                    Designation = post.Designation,
                    Office = post.Office?.OfficeName ?? await _masterData.GetOfficeNameAsync(post.OfficeId),
                    DistrictId = post.DistrictId,
                    District = post.District?.DistrictName ?? await _masterData.GetDistrictNameAsync(post.DistrictId),
                    TalukaId = post.TalukaId,
                    Taluka = post.Taluka?.TalukaName ?? string.Empty,
                    RegionId = postRegion.RegionId,
                    Region = postRegion.RegionName,
                    ClassType = post.ClassType,
                    Status = post.CurrentStatus,
                    OccupiedByEmployeeId = post.OccupiedByEmployeeId,
                    OccupiedByName = post.OccupiedBy?.EmployeeName,
                    YearsAtPost = yearsAtPost,
                    //  IsMahilaITI = post.IsMahilaITI ?? 0,
                    //IsPhITI = post.IsPhITI ?? 0,

                    IsMahilaITI = post.Office?.IsMahilaITI ?? false,
                    IsPhITI = post.Office?.IsPhITI ?? false,
                    AdditionalChargeEmployeeId = post.AdditionalChargeEmployeeId,
                    AdditionalChargeEmployeeName = post.AdditionalChargeEmployee?.EmployeeName
                });
            }

            foreach (var employee in employees)
            {
                var hasApplication = await _applicationRepository.HasActiveApplicationAsync(employee.EmployeeId);
                var notes = new List<string>();
                var eligible = true;
                var empRegion = RegionFor(employee.DistrictId);

                if (employee.YearsAtCurrentPost < request.MinimumYearsAtPost)
                {
                    eligible = false;
                    notes.Add($"Not Eligible: only {employee.YearsAtCurrentPost} year(s) at current posting " +
                              $"(minimum {request.MinimumYearsAtPost} required).");
                }
                else
                {
                    notes.Add($"Eligible: {employee.YearsAtCurrentPost} year(s) at current posting " +
                              $"(minimum {request.MinimumYearsAtPost} met).");
                }

                switch (request.ApplicationRequirement)
                {
                    case TransferApplicationRequirement.MustHaveApplication when !hasApplication:
                        eligible = false;
                        notes.Add("Not Eligible: no active transfer application on file.");
                        break;
                    case TransferApplicationRequirement.MustNotHaveApplication when hasApplication:
                        eligible = false;
                        notes.Add("Not Eligible: an active transfer application already exists.");
                        break;
                    default:
                        notes.Add(hasApplication ? "Transfer application on file." : "No transfer application on file.");
                        break;
                }

                var dto = new EmployeeSuggestionDto
                {
                    EmployeeId = employee.EmployeeId,
                    EmployeeName = employee.EmployeeName,
                    CurrentPostId = employee.CurrentPostId,
                    //CurrentOffice = employee.CurrentOffice?.OfficeName ?? await _masterData.GetOfficeNameAsync(employee.CurrentOfficeId),
                    CurrentOffice = employee.CurrentOffice?.OfficeName    ?? (employee.CurrentOfficeId.HasValue ? await _masterData.GetOfficeNameAsync(employee.CurrentOfficeId.Value): ""),

                    CurrentDistrictId = employee.DistrictId,
                    CurrentDistrict = employee.District?.DistrictName ?? await _masterData.GetDistrictNameAsync(employee.DistrictId),
                    CurrentPost = employee.CurrentPost?.Designation ?? employee.Designation,
                    YearsAtCurrentPost = employee.YearsAtCurrentPost,
                    MonthsAtCurrentPost = employee.MonthsAtCurrentPost,
                    RemainingServiceYears = employee.RemainingServiceYears,
                    RemainingServiceMonths = employee.RemainingServiceMonths,
                    HasTransferApplication = hasApplication,
                    IsEligible = eligible,
                    RegionId = empRegion.RegionId,
                    Region = empRegion.RegionName,
                    CurrentPostIsMahilaITI = employee.CurrentPost?.IsMahilaITI ?? false,
                    CurrentPostIsPhITI = employee.CurrentPost?.IsPhITI ?? false,
                    NativeDistrictId = employee.NativeDistrictId,
                    NativeDistrict = employee.NativeDistrictId.HasValue ? await _masterData.GetDistrictNameAsync(employee.NativeDistrictId.Value) : null,
                    NativeTalukaId = employee.NativeTalukaId,
                    NativeTaluka = employee.NativeTalukaId.HasValue ? await _masterData.GetTalukaNameAsync(employee.NativeTalukaId.Value) : null,
                    RuleMatchingDetails = notes
                };

                if (eligible) result.EligibleEmployees.Add(dto);
                else result.IneligibleEmployees.Add(dto);
            }

            return result;
        }

        public async Task<AllocationValidationResult> ValidateAllocationAsync(AllocationValidationRequest request)
        {
            var errors = await RunAllocationRulesAsync(request.EmployeeId, request.PostId, request.MinimumYearsAtPost, request.MappingType);
            return new AllocationValidationResult { IsValid = errors.Count == 0, Errors = errors };
        }

        // ==================================================================================
        // Draft/staging flow. NONE of GetSavedDraftAsync / SaveDraftAsync / ClearDraftAsync
        // touch the Employee or Post tables — they only read/write TransferDraftAllocations,
        // a completely separate staging table. CommitDraftAsync is the single place in this
        // whole service that writes to Employee/Post, and it only ever runs when the admin
        // explicitly clicks "Commit to Database".
        // ==================================================================================

        public async Task<List<DraftMappingDto>> GetSavedDraftAsync(string userId, string sessionName)
        {
            var rows = await _draftRepository.GetForUserAsync(userId, sessionName);
            return rows.Select(ToDraftMappingDto).ToList();
        }

        public async Task SaveDraftAsync(string userId, string sessionName, List<DraftMappingDto> mappings)
        {
            var rows = mappings.Select(m => new TransferDraftAllocation
            {
                EmployeeId = m.EmployeeId,
                EmployeeName = m.EmployeeName,
                PostId = m.PostId,
                PostLabel = m.PostLabel,
                PreviousPostId = m.PreviousPostId,
                PreviousPostLabel = m.PreviousPostLabel,
                DisplacedEmployeeId = m.DisplacedEmployeeId,
                DisplacedEmployeeName = m.DisplacedEmployeeName,
                MinimumYearsAtPost = m.MinimumYearsAtPost,
                NativeMatchWarning = m.NativeMatchWarning,
                MappingType = m.MappingType
            }).ToList();

            await _draftRepository.ReplaceForUserAsync(userId, sessionName, rows);
        }

        public async Task ClearDraftAsync(string userId, string sessionName)
        {
            await _draftRepository.ClearForUserAsync(userId, sessionName);
        }

        public async Task<List<string>> GetSessionNamesAsync(string userId)
        {
            var names = await _draftRepository.GetSessionNamesAsync(userId);
            return names.Count > 0 ? names : new List<string> { "Default" };
        }

        public async Task DeleteSessionAsync(string userId, string sessionName)
        {
            await _draftRepository.DeleteSessionAsync(userId, sessionName);
        }

        public async Task<SessionSettingsDto?> GetSessionSettingsAsync(string userId, string sessionName)
        {
            var row = await _sessionRepository.GetForUserAsync(userId, sessionName);
            if (row == null) return null;

            return new SessionSettingsDto
            {
                ClassType = row.ClassType,
                CadreId = row.CadreId,
                MinimumYearsAtPost = row.MinimumYearsAtPost,
                ApplicationRequirement = row.ApplicationRequirement,
                EmpDistrictFilter = ParseIntCsv(row.EmpDistrictFilterCsv),
                PostDistrictFilter = ParseIntCsv(row.PostDistrictFilterCsv),
                PostTypeFilter = string.IsNullOrWhiteSpace(row.PostTypeFilterCsv)
                    ? new List<string>()
                    : row.PostTypeFilterCsv.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
                EmpRegionFilter = ParseIntCsv(row.EmpRegionFilterCsv),
                PostRegionFilter = ParseIntCsv(row.PostRegionFilterCsv),
                PostMinYearsAtPost = row.PostMinYearsAtPost
            };
        }

        public async Task SaveSessionSettingsAsync(string userId, string sessionName, SessionSettingsDto settings)
        {
            await _sessionRepository.UpsertAsync(new TransferSuggestionSessionSettings
            {
                UserId = userId,
                SessionName = sessionName,
                ClassType = settings.ClassType,
                CadreId = settings.CadreId,
                MinimumYearsAtPost = settings.MinimumYearsAtPost,
                ApplicationRequirement = settings.ApplicationRequirement,
                EmpDistrictFilterCsv = string.Join(',', settings.EmpDistrictFilter),
                PostDistrictFilterCsv = string.Join(',', settings.PostDistrictFilter),
                PostTypeFilterCsv = string.Join(',', settings.PostTypeFilter),
                EmpRegionFilterCsv = string.Join(',', settings.EmpRegionFilter),
                PostRegionFilterCsv = string.Join(',', settings.PostRegionFilter),
                PostMinYearsAtPost = settings.PostMinYearsAtPost
            });
        }

        private static List<int> ParseIntCsv(string csv) =>
            string.IsNullOrWhiteSpace(csv) ? new List<int>() : csv.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();

        public async Task<CommitDraftResult> CommitDraftAsync(string userId, string userName, string sessionName)
        {
            var draftRows = await _draftRepository.GetForUserAsync(userId, sessionName);
            if (draftRows.Count == 0)
            {
                return new CommitDraftResult { Success = false, Message = "No saved draft to commit.", Errors = { "Nothing has been saved yet — click \"Save Draft\" first." } };
            }

            var errors = new List<string>();
            var succeededIds = new List<int>();

            foreach (var row in draftRows)
            {
                var ruleErrors = await RunAllocationRulesAsync(row.EmployeeId, row.PostId, row.MinimumYearsAtPost, row.MappingType);
                if (ruleErrors.Count > 0)
                {
                    errors.Add($"{row.EmployeeName} \u2192 {row.PostLabel}: {string.Join(' ', ruleErrors)}");
                    continue;
                }

                if (row.MappingType == MappingType.AdditionalCharge)
                {
                    // Deliberately does NOT touch Employee.CurrentPostId or the post's
                    // CurrentStatus/OccupiedByEmployeeId — the post stays substantively vacant.
                    await _postRepository.SetAdditionalChargeAsync(row.PostId, row.EmployeeId, DateTime.UtcNow);

                    await _auditLog.LogAsync(userId, userName, "AdditionalCharge", "Post", row.PostId.ToString(),
                        $"Employee {row.EmployeeId} given additional charge of Post {row.PostId} (committed from draft)");

                    succeededIds.Add(row.DraftId);
                    continue;
                }

                var employee = await _employeeRepository.GetByIdAsync(row.EmployeeId);
                var targetPost = await _postRepository.GetByIdAsync(row.PostId);
                var previousPostId = employee?.CurrentPostId;

                // Displacement: whoever actually holds the post right now (real data,
                // re-checked at commit time — not the snapshot taken when this was staged).
                int? displacedEmployeeId = targetPost?.OccupiedByEmployeeId;
                string? displacedEmployeeName = targetPost?.OccupiedBy?.EmployeeName;
                if (displacedEmployeeId.HasValue && displacedEmployeeId.Value != row.EmployeeId)
                {
                    await _employeeRepository.SetCurrentPostAsync(displacedEmployeeId.Value, null);
                }

                if (previousPostId.HasValue)
                {
                    await _postRepository.MarkVacantAsync(previousPostId.Value);
                }

                var now = DateTime.UtcNow;
                await _postRepository.AssignEmployeeAsync(row.PostId, row.EmployeeId, now);
                await _employeeRepository.SetCurrentPostAsync(row.EmployeeId, row.PostId, now.Date);

                await _auditLog.LogAsync(userId, userName, "Allocate", "Post", row.PostId.ToString(),
                    $"Employee {row.EmployeeId} allocated to Post {row.PostId} (committed from draft)" +
                    (previousPostId.HasValue ? $" (vacated Post {previousPostId})" : "") +
                    (displacedEmployeeId.HasValue && displacedEmployeeId.Value != row.EmployeeId ? $" (displaced Employee {displacedEmployeeId})" : ""));

                succeededIds.Add(row.DraftId);
            }

            if (succeededIds.Count > 0)
            {
                await _draftRepository.RemoveAsync(succeededIds);
            }

            return new CommitDraftResult
            {
                Success = errors.Count == 0,
                CommittedCount = succeededIds.Count,
                Errors = errors,
                Message = errors.Count == 0
                    ? $"{succeededIds.Count} transfer(s) committed to the database."
                    : $"{succeededIds.Count} transfer(s) committed; {errors.Count} could not be applied and remain in the draft for review."
            };
        }

        private static DraftMappingDto ToDraftMappingDto(TransferDraftAllocation d) => new()
        {
            DraftId = d.DraftId,
            EmployeeId = d.EmployeeId,
            EmployeeName = d.EmployeeName,
            PostId = d.PostId,
            PostLabel = d.PostLabel,
            PreviousPostId = d.PreviousPostId,
            PreviousPostLabel = d.PreviousPostLabel,
            DisplacedEmployeeId = d.DisplacedEmployeeId,
            DisplacedEmployeeName = d.DisplacedEmployeeName,
            MinimumYearsAtPost = d.MinimumYearsAtPost,
            NativeMatchWarning = d.NativeMatchWarning,
            MappingType = d.MappingType
        };

        private async Task<List<string>> RunAllocationRulesAsync(int employeeId, int postId, int minimumYears, MappingType mappingType = MappingType.Transfer)
        {
            var errors = new List<string>();

            var employee = await _employeeRepository.GetByIdAsync(employeeId);
            var post = await _postRepository.GetByIdAsync(postId);

            if (employee == null) { errors.Add("Employee not found."); return errors; }
            if (post == null) { errors.Add("Post not found."); return errors; }

            if (employee.ClassType != post.ClassType)
                errors.Add($"Class mismatch: {employee.ClassType} employee cannot be assigned to a {post.ClassType} post.");

            // Filled posts are allowed as a Transfer target: assigning someone here displaces
            // whoever currently holds it (see CommitDraftAsync) rather than being rejected.
            // Additional charge is different — it only ever applies to a VACANT post, since the
            // whole point is covering a post that has no substantive holder.
            if (mappingType == MappingType.AdditionalCharge && post.CurrentStatus != PostStatus.Vacant)
                errors.Add("Additional charge can only be given for a vacant post.");

            if (employee.YearsAtCurrentPost < minimumYears)
                errors.Add($"Employee has only {employee.YearsAtCurrentPost} year(s) at current posting (minimum {minimumYears} required).");

            if (employee.EmploymentStatus == EmploymentStatus.Retired)
                errors.Add("Employee is retired and cannot be allocated to a post.");

            return errors;
        }

        //public async Task<EmployeeBasicDetailsDto?> GetEmployeeBasicDetailsAsync(int employeeId)
        //{
        //    var employee = await _employeeRepository.GetByIdAsync(employeeId);

        //    if (employee == null)
        //        return null;

        //    return new EmployeeBasicDetailsDto
        //    {
        //        EmployeeId = employee.EmployeeId,
                
        //        EmployeeName = employee.EmployeeName,
        //        Designation = employee.Designation,
        //        CurrentOffice = employee.CurrentOffice?.OfficeName ?? "",
        //        CurrentDistrict = employee.District?.DistrictName ?? "",
        //        YearsAtCurrentPost = employee.YearsAtCurrentPost,
        //        MonthsAtCurrentPost = employee.MonthsAtCurrentPost,
        //        RemainingServiceYears = employee.RemainingServiceYears,
        //        HasTransferApplication =
        //            await _applicationRepository.HasActiveApplicationAsync(employee.EmployeeId)
        //    };
        //}

        public async Task<EmployeeDetailsDto?> GetEmployeeBasicDetailsAsync(int employeeId)
        {
            var employee = await _employeeRepository.GetByIdAsync(employeeId);

            if (employee == null)
                return null;

            var hasApplication =
                await _applicationRepository.HasActiveApplicationAsync(employeeId);

            DateTime retirementDate =
                employee.DateOfBirth.AddYears(58);   // or 60 as per Govt rule

            return new EmployeeDetailsDto
            {
                EmployeeId = employee.EmployeeId,

                EmployeeCode = employee.EmployeeId.ToString(),

                EmployeeName = employee.EmployeeName,

                Gender = employee.Gender,

                ClassName = employee.ClassType.ToString(),

                Designation = employee.Designation,

                EmploymentStatus = employee.EmploymentStatus.ToString(),

                CurrentOffice =
                    employee.CurrentOffice?.OfficeName
                    ?? "",

                CurrentDistrict =
                    employee.District?.DistrictName
                    ?? "",

                CurrentTaluka =
                    employee.Taluka?.TalukaName
                    ?? "",

                CurrentPost =
                    employee.CurrentPost?.Designation
                    ?? "",

                CurrentPostDate =
                    employee.DateOfAppointmentAtPresentPost.ToString("dd-MM-yyyy"),

                YearsAtCurrentPost =
                    employee.YearsAtCurrentPost,

                DateOfBirth =
                    employee.DateOfBirth.ToString("dd-MM-yyyy"),

                RetirementDate =
                    retirementDate.ToString("dd-MM-yyyy"),

                RemainingServiceYears =
                    employee.RemainingServiceYears,

                NativePlace =
                    employee.NativePlace,

                NativeDistrict =
                    employee.NativeDistrictId.HasValue
                        ? await _masterData.GetDistrictNameAsync(employee.NativeDistrictId.Value)
                        : "",

                NativeTaluka =
                    employee.NativeTalukaId.HasValue
                        ? await _masterData.GetTalukaNameAsync(employee.NativeTalukaId.Value)
                        : "",

                MobileNumber =
                    employee.MobileNumber,

                EmailAddress =
                    employee.EmailAddress,

                HasTransferApplication =
                    hasApplication,

                IsMahilaITI =
                    employee.CurrentOffice?.IsMahilaITI ?? false,

                IsPHITI =
                    employee.CurrentOffice?.IsPhITI ?? false,



                Cadre =
                    employee.CadreId == 1 ? "Employment" : "Training"
            };
        }
    }
}
