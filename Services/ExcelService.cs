using ClosedXML.Excel;
using TMS.Web.Models;

namespace TMS.Web.Services
{
    public interface IExcelService
    {
        byte[] ExportPosts(List<Post> posts);
        byte[] ExportEmployees(List<Employee> employees);
        List<EmployeeImportRow> ParseEmployeeImport(Stream fileStream);
    }

    public class EmployeeImportRow
    {
        public string EmployeeName { get; set; } = string.Empty;
        public string Gender { get; set; } = string.Empty;
        public string ClassType { get; set; } = string.Empty;
        public string Designation { get; set; } = string.Empty;
        public string District { get; set; } = string.Empty;
        public DateTime DateOfBirth { get; set; }
        public DateTime DateOfAppointment { get; set; }
        public string MobileNumber { get; set; } = string.Empty;
        public string EmailAddress { get; set; } = string.Empty;
        public List<string> ValidationErrors { get; set; } = new();
    }

    public class ExcelService : IExcelService
    {
        public byte[] ExportPosts(List<Post> posts)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Posts");

            string[] headers = { "Post ID", "Designation", "Class", "District", "Taluka", "Office", "Post Type", "Status", "Occupied By", "Occupied Since" };
            for (int i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
            sheet.Row(1).Style.Font.Bold = true;

            int row = 2;
            foreach (var p in posts)
            {
                sheet.Cell(row, 1).Value = p.PostId;
                sheet.Cell(row, 2).Value = p.Designation;
                sheet.Cell(row, 3).Value = p.ClassType.ToString();
                sheet.Cell(row, 4).Value = p.District?.DistrictName ?? "";
                sheet.Cell(row, 5).Value = p.Taluka?.TalukaName ?? "";
                sheet.Cell(row, 6).Value = p.Office?.OfficeName ?? "";
                sheet.Cell(row, 7).Value = p.PostType.ToString();
                sheet.Cell(row, 8).Value = p.CurrentStatus.ToString();
                sheet.Cell(row, 9).Value = p.OccupiedBy?.EmployeeName ?? "";
                if (p.OccupiedSince.HasValue) sheet.Cell(row, 10).Value = p.OccupiedSince.Value.ToString("yyyy-MM-dd");
                row++;
            }
            sheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public byte[] ExportEmployees(List<Employee> employees)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Employees");

            string[] headers = { "Employee ID", "Name", "Gender", "Class", "Designation", "District", "Current Post",
                "Date of Birth", "Date of Appointment", "Date of Retirement", "Years at Post", "Mobile", "Email", "Status" };
            for (int i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
            sheet.Row(1).Style.Font.Bold = true;

            int row = 2;
            foreach (var e in employees)
            {
                sheet.Cell(row, 1).Value = e.EmployeeId;
                sheet.Cell(row, 2).Value = e.EmployeeName;
                sheet.Cell(row, 3).Value = e.Gender;
                sheet.Cell(row, 4).Value = e.ClassType.ToString();
                sheet.Cell(row, 5).Value = e.Designation;
                sheet.Cell(row, 6).Value = e.District?.DistrictName ?? "";
                sheet.Cell(row, 7).Value = e.CurrentPost?.Designation ?? "";
                sheet.Cell(row, 8).Value = e.DateOfBirth.ToString("yyyy-MM-dd");
                sheet.Cell(row, 9).Value = e.DateOfAppointmentAtPresentPost.ToString("yyyy-MM-dd");
                sheet.Cell(row, 10).Value = e.DateOfRetirement.ToString("yyyy-MM-dd");
                sheet.Cell(row, 11).Value = e.YearsAtCurrentPost;
                sheet.Cell(row, 12).Value = e.MobileNumber;
                sheet.Cell(row, 13).Value = e.EmailAddress;
                sheet.Cell(row, 14).Value = e.EmploymentStatus.ToString();
                row++;
            }
            sheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public List<EmployeeImportRow> ParseEmployeeImport(Stream fileStream)
        {
            var results = new List<EmployeeImportRow>();
            using var workbook = new XLWorkbook(fileStream);
            var sheet = workbook.Worksheet(1);
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;

            // Expected columns: Name, Gender, ClassType, Designation, District, DOB, DOA, Mobile, Email
            for (int row = 2; row <= lastRow; row++)
            {
                var name = sheet.Cell(row, 1).GetString();
                if (string.IsNullOrWhiteSpace(name)) continue;

                var importRow = new EmployeeImportRow
                {
                    EmployeeName = name,
                    Gender = sheet.Cell(row, 2).GetString(),
                    ClassType = sheet.Cell(row, 3).GetString(),
                    Designation = sheet.Cell(row, 4).GetString(),
                    District = sheet.Cell(row, 5).GetString(),
                    MobileNumber = sheet.Cell(row, 8).GetString(),
                    EmailAddress = sheet.Cell(row, 9).GetString()
                };

                if (sheet.Cell(row, 6).TryGetValue(out DateTime dob)) importRow.DateOfBirth = dob;
                else importRow.ValidationErrors.Add($"Row {row}: invalid Date of Birth.");

                if (sheet.Cell(row, 7).TryGetValue(out DateTime doa)) importRow.DateOfAppointment = doa;
                else importRow.ValidationErrors.Add($"Row {row}: invalid Date of Appointment.");

                if (importRow.ClassType != "Class1" && importRow.ClassType != "Class2" &&
                    importRow.ClassType != "Class-1" && importRow.ClassType != "Class-2")
                    importRow.ValidationErrors.Add($"Row {row}: Class Type must be Class-1 or Class-2.");

                results.Add(importRow);
            }

            return results;
        }
    }
}
