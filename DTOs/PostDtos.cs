using System.ComponentModel.DataAnnotations;
using TMS.Web.Models;

namespace TMS.Web.DTOs
{
    public class PostFormDto
    {
        public int PostId { get; set; }

        [Required(ErrorMessage = "Designation is required.")]
        public string Designation { get; set; } = string.Empty;

        [Required(ErrorMessage = "Select a class type.")]
        public ClassType ClassType { get; set; }

        [Required(ErrorMessage = "Select a district.")]
        public int DistrictId { get; set; }

        [Required(ErrorMessage = "Select a taluka.")]
        public int TalukaId { get; set; }

        [Required(ErrorMessage = "Select a city.")]
        public int CityId { get; set; }

        [Required(ErrorMessage = "Select an office.")]
        public int OfficeId { get; set; }

        [Required(ErrorMessage = "Select a post type.")]
        public PostType PostType { get; set; }

        public PostStatus CurrentStatus { get; set; }

        public int? OccupiedByEmployeeId { get; set; }
        public DateTime? OccupiedSince { get; set; }
        public bool IsDeputation { get; set; }
        public bool IsLoanService { get; set; }

        public bool IsDDO { get; set; }
        public bool IsMahilaITI { get; set; }
        public bool IsNodalITI { get; set; }
        public bool IsPhITI { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "Sanctioned seats can't be negative.")]
        public int? SanctionedSeats { get; set; }

        [StringLength(2000)]
        public string? Projects { get; set; }
    }

    public class PostFilterDto
    {
        public string? Search { get; set; }
        public ClassType? ClassType { get; set; }
        public PostStatus? Status { get; set; }
        public int? DistrictId { get; set; }
        public int? TalukaId { get; set; }
        public int? CityId { get; set; }
        public int? OfficeId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class PagedResult<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    }
}
