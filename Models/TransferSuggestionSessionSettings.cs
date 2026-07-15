using System.ComponentModel.DataAnnotations;

namespace TMS.Web.Models
{
    /// <summary>
    /// One row per (user, session name). Holds the Transfer Suggestion wizard inputs
    /// (Class/Cadre/Duration/Application rule) and the client-side display filters, so
    /// "Save Session" can resume the whole working session — not just the staged mappings —
    /// exactly where it was left. A user can have several named sessions at once.
    /// </summary>
    public class TransferSuggestionSessionSettings
    {
        public int SessionSettingsId { get; set; }

        [Required, StringLength(450)]
        public string UserId { get; set; } = string.Empty;

        [Required, StringLength(150)]
        public string SessionName { get; set; } = "Default";

        public ClassType ClassType { get; set; }
        public int? CadreId { get; set; }
        public int MinimumYearsAtPost { get; set; } = 5;
        public TransferApplicationRequirement ApplicationRequirement { get; set; }

        [StringLength(500)]
        public string EmpDistrictFilterCsv { get; set; } = string.Empty;
        [StringLength(500)]
        public string PostDistrictFilterCsv { get; set; } = string.Empty;
        [StringLength(50)]
        public string PostTypeFilterCsv { get; set; } = string.Empty;
        [StringLength(500)]
        public string EmpRegionFilterCsv { get; set; } = string.Empty;
        [StringLength(500)]
        public string PostRegionFilterCsv { get; set; } = string.Empty;
        public int? PostMinYearsAtPost { get; set; }


        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
