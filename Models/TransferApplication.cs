using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TMS.Web.Models
{
    public class TransferApplication
    {
        public int ApplicationId { get; set; }

        public int EmployeeId { get; set; }
        public Employee? Employee { get; set; }

        /// <summary>Stored as comma-separated ApplicationType enum values (e.g. "1,3,5")
        /// so an application can carry more than one reason/type.</summary>
        [StringLength(100)]
        public string ApplicationTypesRaw { get; set; } = string.Empty;

        [NotMapped]
        public List<ApplicationType> ApplicationTypes
        {
            get => string.IsNullOrWhiteSpace(ApplicationTypesRaw)
                ? new List<ApplicationType>()
                : ApplicationTypesRaw.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => (ApplicationType)int.Parse(s)).ToList();
            set => ApplicationTypesRaw = string.Join(',', value.Select(v => (int)v));
        }

        [Required, StringLength(1000)]
        public string Reason { get; set; } = string.Empty;

        public int? PreferredDistrictId { get; set; }
        public int? PreferredTalukaId { get; set; }
        public int? PreferredCityId { get; set; }

        /// <summary>Stored as comma-separated Office ids. Max 3, enforced by the controller
        /// (kept as a plain string here rather than a join table since it's a small, bounded list).</summary>
        [StringLength(50)]
        public string PreferredOfficeIdsRaw { get; set; } = string.Empty;

        [NotMapped]
        public List<int> PreferredOfficeIds
        {
            get => string.IsNullOrWhiteSpace(PreferredOfficeIdsRaw)
                ? new List<int>()
                : PreferredOfficeIdsRaw.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
            set => PreferredOfficeIdsRaw = string.Join(',', value.Take(3));
        }

        [StringLength(300)]
        public string? SupportingDocumentPath { get; set; }

        [DataType(DataType.Date)]
        public DateTime ApplicationDate { get; set; } = DateTime.Today;

        public ApplicationStatus Status { get; set; } = ApplicationStatus.Draft;
    }
}
