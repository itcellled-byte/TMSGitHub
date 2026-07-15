using System.ComponentModel.DataAnnotations;
using TMS.Web.Models;

namespace TMS.Web.DTOs
{
    public class PostEmpFormDto
    {
        public int PostEmpId { get; set; }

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
        public int OfficeEmpId { get; set; }

        [Required(ErrorMessage = "Select a post type.")]
        public PostType PostType { get; set; }

        public PostStatus CurrentStatus { get; set; }

        public int? OccupiedByEmployeeId { get; set; }
        public DateTime? OccupiedSince { get; set; }
        public bool IsDeputation { get; set; }
        public bool IsLoanService { get; set; }
    }

    public class PostEmpFilterDto
    {
        public string? Search { get; set; }
        public ClassType? ClassType { get; set; }
        public PostStatus? Status { get; set; }
        public int? DistrictId { get; set; }
        public int? TalukaId { get; set; }
        public int? CityId { get; set; }
        public int? OfficeEmpId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }
}
