namespace TMS.Web.DTOs
{
    public class EmployeeDetailsDto
    {
        public int EmployeeId { get; set; }
        public string EmployeeCode { get; set; } = "";
        public string EmployeeName { get; set; } = "";
        public string Gender { get; set; } = "";

        public string ClassName { get; set; } = "";
        public string Designation { get; set; } = "";
        public string EmploymentStatus { get; set; } = "";

        public string CurrentOffice { get; set; } = "";
        public string CurrentDistrict { get; set; } = "";
        public string CurrentTaluka { get; set; } = "";

        public string CurrentPost { get; set; } = "";

        public string CurrentPostDate { get; set; } = "";

        public int YearsAtCurrentPost { get; set; }

        public string DateOfBirth { get; set; } = "";
        public string RetirementDate { get; set; } = "";

        public int RemainingServiceYears { get; set; }

        public string NativePlace { get; set; } = "";
        public string NativeDistrict { get; set; } = "";
        public string NativeTaluka { get; set; } = "";

        public string MobileNumber { get; set; } = "";
        public string EmailAddress { get; set; } = "";

        public bool HasTransferApplication { get; set; }

        public bool IsMahilaITI { get; set; }
        public bool IsPHITI { get; set; }

        public string Cadre { get; set; } = "";
    }
}
