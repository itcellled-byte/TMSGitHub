using System.ComponentModel.DataAnnotations;
using TMS.Web.Models;

namespace TMS.Web.DTOs
{
    public class EmployeeFormDto
    {
        public int EmployeeId { get; set; }

        [Required(ErrorMessage = "Employee name is required.")]
        public string EmployeeName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Gender is required.")]
        public string Gender { get; set; } = string.Empty;

        [Required(ErrorMessage = "Select a class type.")]
        public ClassType ClassType { get; set; }
        public int CadreId { get; set; }

        [Required(ErrorMessage = "Designation is required.")]
        public string Designation { get; set; } = string.Empty;

        public int? CurrentPostId { get; set; }
        public int? CurrentOfficeId { get; set; }
        public int? CurrentOfficeEmpId { get; set; }


        [Required(ErrorMessage = "Select a district.")]
        public int DistrictId { get; set; }
        public int? TalukaId { get; set; }
        public int? CityId { get; set; }

        [Required(ErrorMessage = "Date of birth is required.")]
        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; }

        [Required(ErrorMessage = "Date of appointment is required.")]
        [DataType(DataType.Date)]
        public DateTime DateOfAppointmentAtPresentPost { get; set; }

        public int? NativeDistrictId { get; set; }
        public int? NativeTalukaId { get; set; }

        [Phone]
        public string MobileNumber { get; set; } = string.Empty;

        [EmailAddress]
        public string EmailAddress { get; set; } = string.Empty;

        public EmploymentStatus EmploymentStatus { get; set; } = EmploymentStatus.Active;
    }

    public class EmployeeFilterDto
    {
        public string? Search { get; set; }
        public ClassType? ClassType { get; set; }
        public int? CadreId { get; set; }
        public EmploymentStatus? EmploymentStatus { get; set; }
        public int? DistrictId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class DashboardStatsDto
    {
        public int TotalPosts { get; set; }
        public int TotalClass1Posts { get; set; }
        public int TotalClass2Posts { get; set; }

        public int FilledPosts { get; set; }
        public int FilledClass1 { get; set; }
        public int FilledClass2 { get; set; }

        public int VacantPosts { get; set; }
        public int VacantClass1 { get; set; }
        public int VacantClass2 { get; set; }

        public int DeputationCount { get; set; }
        public int LoanServiceCount { get; set; }

        public Dictionary<string, int> DesignationWiseFilled { get; set; } = new();
        public Dictionary<string, int> DesignationWiseVacant { get; set; } = new();
        public Dictionary<string, int> DistrictWiseVacancy { get; set; } = new();
        public Dictionary<string, int> OfficeTypeWiseVacancy { get; set; } = new();
    }
}
