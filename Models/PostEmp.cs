using System.ComponentModel.DataAnnotations;

namespace TMS.Web.Models
{
    /// <summary>
    /// Post Management (Emp) — a deliberately separate table from Post, not a shared one
    /// with conditional fields. Employment Cadre posts use the OfficeEmp master (a different
    /// table from the ITI-based Office master), and don't carry any of the ITI-specific
    /// flags (Mahila/Nodal/Ph ITI, sanctioned seats, projects) that Post has.
    /// </summary>
    public class PostEmp
    {
        public int PostEmpId { get; set; }

        [Required, StringLength(200)]
        public string Designation { get; set; } = string.Empty;

        public ClassType ClassType { get; set; }

        public int DistrictId { get; set; }
        public District? District { get; set; }
        public int TalukaId { get; set; }
        public Taluka? Taluka { get; set; }
        public int CityId { get; set; }
        public City? City { get; set; }

        public int OfficeEmpId { get; set; }
        public OfficeEmp? OfficeEmp { get; set; }

        public PostType PostType { get; set; }
        public PostStatus CurrentStatus { get; set; } = PostStatus.Vacant;

        public int? OccupiedByEmployeeId { get; set; }
        public Employee? OccupiedBy { get; set; }
        public DateTime? OccupiedSince { get; set; }

        public bool IsDeputation { get; set; }
        public bool IsLoanService { get; set; }
    }
}
