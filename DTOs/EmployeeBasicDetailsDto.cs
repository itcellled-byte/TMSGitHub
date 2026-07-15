namespace TMS.Web.DTOs
{
    public class EmployeeBasicDetailsDto
    {
        public int EmployeeId { get; set; }
        public string? EmployeeName { get; set; }
        public string? Designation { get; set; }
        public string? CurrentOffice { get; set; }
        public string? CurrentDistrict { get; set; }
        public int YearsAtCurrentPost { get; set; }
        public int MonthsAtCurrentPost { get; set; }
        public int RemainingServiceYears { get; set; }
        public bool HasTransferApplication { get; set; }
    }
}
