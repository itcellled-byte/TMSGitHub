using TMS.Web.Models;

namespace TMS.Web.DTOs
{
    /// <summary>
    /// Inputs that actually trigger a new server-side generation. District, Post Type,
    /// and any other location/status narrowing are deliberately NOT here — those are
    /// applied client-side, after generation, as pure display filters (see the Index view),
    /// so switching them can never disturb an in-progress session mapping.
    /// </summary>
    public class TransferSuggestionRequest
    {
        public ClassType ClassType { get; set; }
        public int? CadreId { get; set; }
        public int MinimumYearsAtPost { get; set; } = 5;
        public TransferApplicationRequirement ApplicationRequirement { get; set; } = TransferApplicationRequirement.Either;
    }

    public class EmployeeSuggestionDto
    {
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public int? CurrentPostId { get; set; }
        public string CurrentOffice { get; set; } = string.Empty;
        public int CurrentDistrictId { get; set; }
        public string CurrentDistrict { get; set; } = string.Empty;
        public string CurrentTaluka { get; set; } = string.Empty;
        public string CurrentPost { get; set; } = string.Empty;
        public int YearsAtCurrentPost { get; set; }
        public int MonthsAtCurrentPost { get; set; }
        public int RemainingServiceYears { get; set; }
        public int RemainingServiceMonths { get; set; }
        public bool HasTransferApplication { get; set; }
        public bool IsEligible { get; set; }

        public int? RegionId { get; set; }
        public string? Region { get; set; }

        // Reflects the post this employee is CURRENTLY sitting in — used for the
        // Mahila ITI / Ph ITI card highlighting.
        public bool CurrentPostIsMahilaITI { get; set; }
        public bool CurrentPostIsPhITI { get; set; }

        // Used for the Class-1 (native district) / Class-2 (native taluka) same-native-location warning.
        public int? NativeDistrictId { get; set; }
        public string? NativeDistrict { get; set; }
        public int? NativeTalukaId { get; set; }
        public string? NativeTaluka { get; set; }

        public List<string> RuleMatchingDetails { get; set; } = new();
    }

    public class PostSuggestionDto
    {
        public int PostId { get; set; }
        public string Designation { get; set; } = string.Empty;
        public string Office { get; set; } = string.Empty;
        public int DistrictId { get; set; }
        public string District { get; set; } = string.Empty;
        public int? TalukaId { get; set; }
        public string Taluka { get; set; } = string.Empty;
        public int? RegionId { get; set; }
        public string? Region { get; set; }
        public ClassType ClassType { get; set; }
        public PostStatus Status { get; set; }
        public int? OccupiedByEmployeeId { get; set; }
        public string? OccupiedByName { get; set; }

        /// <summary>Years the current occupant has held this post (null if vacant or unknown).</summary>
        public int? YearsAtPost { get; set; }

        public bool IsMahilaITI { get; set; }
        public bool IsPhITI { get; set; }

        // Existing (already-committed) additional charge holder, if any — separate from
        // the substantive OccupiedByEmployeeId.
        public int? AdditionalChargeEmployeeId { get; set; }
        public string? AdditionalChargeEmployeeName { get; set; }
    }

    public class SuggestionResultDto
    {
        public List<EmployeeSuggestionDto> EligibleEmployees { get; set; } = new();
        public List<EmployeeSuggestionDto> IneligibleEmployees { get; set; } = new();
        public List<PostSuggestionDto> AvailablePosts { get; set; } = new();
    }

    public class AllocationValidationRequest
    {
        public int EmployeeId { get; set; }
        public int PostId { get; set; }
        public int MinimumYearsAtPost { get; set; } = 5;
        public MappingType MappingType { get; set; } = MappingType.Transfer;
    }

    public class AllocationValidationResult
    {
        public bool IsValid { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    /// <summary>
    /// One row of the on-screen "Session Transfer Mappings" table. Nothing here has
    /// touched the real Employee/Post tables — it's a plain description of a proposed
    /// move, kept client-side until "Save Draft" persists it, and only ever applied to
    /// the real tables by CommitDraftAsync.
    /// </summary>
    public class DraftMappingDto
    {
        public int DraftId { get; set; }
        public int EmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public int PostId { get; set; }
        public string PostLabel { get; set; } = string.Empty;
        public int? PreviousPostId { get; set; }
        public string? PreviousPostLabel { get; set; }
        public int? DisplacedEmployeeId { get; set; }
        public string? DisplacedEmployeeName { get; set; }
        public int MinimumYearsAtPost { get; set; } = 5;

        /// <summary>True if this move was flagged at staging time because the employee's
        /// native district (Class-1) or native taluka (Class-2) matches the target post's.</summary>
        public bool NativeMatchWarning { get; set; }
        public MappingType MappingType { get; set; } = MappingType.Transfer;
    }

    public class SaveDraftRequest
    {
        public List<DraftMappingDto> Mappings { get; set; } = new();
    }

    /// <summary>
    /// Result of applying the *saved* draft table to the real Employee/Post tables.
    /// Rows that fail re-validation at commit time (e.g. someone else changed state since
    /// the draft was staged) are reported in Errors and left in the draft table for review;
    /// everything else is applied, audit-logged, and cleared from the draft table.
    /// </summary>
    public class CommitDraftResult
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public int CommittedCount { get; set; }
        public List<string> Errors { get; set; } = new();
    }

    /// <summary>The whole working session, beyond just the staged mappings: wizard inputs
    /// plus the client-side display filters. Saved/restored together with the draft so a
    /// long session can be resumed exactly where it was left off.</summary>
    public class SessionSettingsDto
    {
        public ClassType ClassType { get; set; }
        public int? CadreId { get; set; }
        public int MinimumYearsAtPost { get; set; } = 5;
        public TransferApplicationRequirement ApplicationRequirement { get; set; }
        public List<int> EmpDistrictFilter { get; set; } = new();
        public List<int> PostDistrictFilter { get; set; } = new();
        public List<string> PostTypeFilter { get; set; } = new(); // "vacant" / "filled"
        public List<int> EmpRegionFilter { get; set; } = new();
        public List<int> PostRegionFilter { get; set; } = new();
        public int? PostMinYearsAtPost { get; set; }
    }
}
