using System.ComponentModel.DataAnnotations;

namespace TMS.Web.Models
{
    public class Employee
    {
        public int EmployeeId { get; set; }

        [Required, StringLength(150)]
        public string EmployeeName { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string Gender { get; set; } = string.Empty;

        public ClassType ClassType { get; set; }

        public int CadreId { get; set; }
        public Cadre? Cadre { get; set; }

        [Required, StringLength(150)]
        public string Designation { get; set; } = string.Empty;

        public int? CurrentPostId { get; set; }
        public Post? CurrentPost { get; set; }
        public int? CurrentOfficeId { get; set; }
        public Office? CurrentOffice { get; set; }

        public int? CurrentOfficeEmpId { get; set; }   // Employment Office
        public OfficeEmp? CurrentOfficeEmp { get; set; }


        public int DistrictId { get; set; }
        public District? District { get; set; }
        public int? TalukaId { get; set; }
        public Taluka? Taluka { get; set; }
        public int? CityId { get; set; }
        public City? City { get; set; }

        [DataType(DataType.Date)]
        public DateTime DateOfBirth { get; set; }

        [DataType(DataType.Date)]
        public DateTime DateOfAppointmentAtPresentPost { get; set; }

        public int? NativeDistrictId { get; set; }
        public int? NativeTalukaId { get; set; }

        public string? NativePlace { get; set; }

        [StringLength(15)]
        public string MobileNumber { get; set; } = string.Empty;

        [StringLength(150), EmailAddress]
        public string EmailAddress { get; set; } = string.Empty;

        public EmploymentStatus EmploymentStatus { get; set; }

        private const int RetirementAge = 58;

        public DateTime DateOfRetirement => DateOfBirth.AddYears(RetirementAge);

        public int RemainingServiceYears
        {
            get
            {
                var today = DateTime.Today;
                if (DateOfRetirement <= today) return 0;
                int years = DateOfRetirement.Year - today.Year;
                if (DateOfRetirement.AddYears(-years) > today) years--;
                return years;
            }
        }

        /// <summary>Whole months left until retirement, beyond the full years already
        /// counted in RemainingServiceYears (0-11).</summary>
        public int RemainingServiceMonths
        {
            get
            {
                var today = DateTime.Today;
                if (DateOfRetirement <= today) return 0;
                var afterFullYears = today.AddYears(RemainingServiceYears);
                int months = ((DateOfRetirement.Year - afterFullYears.Year) * 12) + (DateOfRetirement.Month - afterFullYears.Month);
                if (afterFullYears.AddMonths(months) > DateOfRetirement) months--;
                return Math.Max(months, 0);
            }
        }

        public int YearsAtCurrentPost
        {
            get
            {
                var today = DateTime.Today;
                int years = today.Year - DateOfAppointmentAtPresentPost.Year;
                if (DateOfAppointmentAtPresentPost.AddYears(years) > today) years--;
                return Math.Max(years, 0);
            }
        }

        /// <summary>Whole months elapsed since appointment at the current post, beyond
        /// the full years already counted in YearsAtCurrentPost (0-11).</summary>
        public int MonthsAtCurrentPost
        {
            get
            {
                var today = DateTime.Today;
                var afterFullYears = DateOfAppointmentAtPresentPost.AddYears(YearsAtCurrentPost);
                if (afterFullYears > today) return 0;
                int months = ((today.Year - afterFullYears.Year) * 12) + (today.Month - afterFullYears.Month);
                if (afterFullYears.AddMonths(months) > today) months--;
                return Math.Max(months, 0);
            }
        }

        /// <summary>e.g. "3 yr 7 mo" — used for the "Posting for" column.</summary>
        public string PostingForDisplay => $"{YearsAtCurrentPost} yr {MonthsAtCurrentPost} mo";

        public int Age
        {
            get
            {
                var today = DateTime.Today;
                int age = today.Year - DateOfBirth.Year;
                if (DateOfBirth.AddYears(age) > today) age--;
                return age;
            }
        }
    }
}
