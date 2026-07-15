using System.ComponentModel.DataAnnotations;

namespace TMS.Web.Models
{
    /// <summary>
    /// A single staged (not-yet-real) transfer move. Rows here are created only when the
    /// admin explicitly clicks "Save Draft" in the Transfer Suggestion screen, and are
    /// applied to the real Employee/Post tables only when "Commit to Database" is clicked
    /// (see TransferSuggestionService.CommitDraftAsync). Nothing here ever touches
    /// Employees or Posts directly — it is purely a staging record.
    /// </summary>
    public class TransferDraftAllocation
    {
        public int DraftId { get; set; }

        [Required, StringLength(450)]
        public string CreatedByUserId { get; set; } = string.Empty;

        /// <summary>Which named session this staged row belongs to (a user can have several).
        /// Defaults to "Default" for a user's first/unnamed session.</summary>
        [Required, StringLength(150)]
        public string SessionName { get; set; } = "Default";

        /// <summary>Order the moves were staged in — replayed in this order on commit
        /// so displacement/vacate logic is applied correctly.</summary>
        public int SequenceOrder { get; set; }

        public int EmployeeId { get; set; }
        [StringLength(150)]
        public string EmployeeName { get; set; } = string.Empty;

        public int PostId { get; set; }
        [StringLength(300)]
        public string PostLabel { get; set; } = string.Empty;

        /// <summary>Employee's real current post at the time this row was staged
        /// (what should be marked vacant on commit).</summary>
        public int? PreviousPostId { get; set; }
        [StringLength(300)]
        public string? PreviousPostLabel { get; set; }

        /// <summary>Who this move would displace from the target post, if anyone
        /// (as known at staging time — re-checked again at commit time).</summary>
        public int? DisplacedEmployeeId { get; set; }
        [StringLength(150)]
        public string? DisplacedEmployeeName { get; set; }

        public int MinimumYearsAtPost { get; set; }

        public bool NativeMatchWarning { get; set; }

        /// <summary>Transfer (default, vacate+reassign) or AdditionalCharge (employee keeps
        /// their post, also takes charge of a separate vacant post).</summary>
        public MappingType MappingType { get; set; } = MappingType.Transfer;

      //  public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public DateTime CreatedOn{ get; set; } = DateTime.UtcNow;
    }
}
