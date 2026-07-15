using System.ComponentModel.DataAnnotations;

namespace TMS.Web.Models
{
    public class Post
    {
        public int PostId { get; set; }

        [Required, StringLength(150)]
        public string Designation { get; set; } = string.Empty;

        public ClassType ClassType { get; set; }

        [StringLength(100)]
        public string State { get; set; } = "Gujarat";

        public int DistrictId { get; set; }
        public District? District { get; set; }
        public int TalukaId { get; set; }
        public Taluka? Taluka { get; set; }
        public int CityId { get; set; }
        public City? City { get; set; }
        public int OfficeId { get; set; }
        public Office? Office { get; set; }

        public PostType PostType { get; set; }
        public PostStatus CurrentStatus { get; set; }

        public int? OccupiedByEmployeeId { get; set; }
        public Employee? OccupiedBy { get; set; }
        public DateTime? OccupiedSince { get; set; }

        /// <summary>Employee holding ADDITIONAL charge of this (still substantively vacant)
        /// post, separate from OccupiedByEmployeeId. Open-ended until manually revoked; an
        /// employee can hold additional charge of more than one post at once.</summary>
        public int? AdditionalChargeEmployeeId { get; set; }
        public Employee? AdditionalChargeEmployee { get; set; }
        public DateTime? AdditionalChargeSince { get; set; }
        public bool IsDeputation { get; set; }
        public bool IsLoanService { get; set; }

        //public bool IsDDO { get; set; }
         public bool IsMahilaITI { get; set; }
         public bool IsNodalITI { get; set; }
         public bool IsPhITI { get; set; }
        public int? SanctionedSeats { get; set; }
        [StringLength(2000)]
        public string? Projects { get; set; }
    }
}
