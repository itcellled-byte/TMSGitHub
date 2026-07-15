using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TMS.Web.Models;

namespace TMS.Web.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context, UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            // Applies any pending EF Core migrations. Run `dotnet ef migrations add InitialCreate`
            // once before first deploy (see README.md).
            await context.Database.MigrateAsync();

            // ---- Role + Super Administrator account ----
            const string roleName = "SuperAdministrator";
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }

            const string adminEmail = "admin@gujaratlabour.gov.in";
            if (await userManager.FindByEmailAsync(adminEmail) is null)
            {
                var admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "Super Administrator",
                    EmailConfirmed = true
                };
                // CHANGE THIS PASSWORD before deploying to production.
                var result = await userManager.CreateAsync(admin, "ChangeMe@2026!");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, roleName);
                }
            }

            // ---- Cadres (seeded unconditionally, even if districts/employees already exist,
            // since existing employee records need a valid CadreId to satisfy the FK) ----
            if (!context.Cadres.Any())
            {
                context.Cadres.AddRange(
                    new Cadre { CadreName = "Skill Development Cadre" },
                    new Cadre { CadreName = "Employment Cadre" });
                await context.SaveChangesAsync();
            }
            var defaultCadre = await context.Cadres.OrderBy(c => c.CadreId).FirstAsync();
            // Backfill any existing employees left without a cadre (e.g. from before this feature).
            var employeesMissingCadre = context.Employees.Where(e => e.CadreId == 0).ToList();
            if (employeesMissingCadre.Count > 0)
            {
                foreach (var e in employeesMissingCadre) e.CadreId = defaultCadre.CadreId;
                await context.SaveChangesAsync();
            }

            if (context.Districts.Any()) return; // masters + sample data already seeded

            // ---- Districts ----
            var districts = new[] { "Ahmedabad", "Surat", "Vadodara", "Rajkot", "Gandhinagar", "Bhavnagar", "Anand" }
                .Select(name => new District { DistrictName = name }).ToList();
            context.Districts.AddRange(districts);
            await context.SaveChangesAsync();

            // ---- Talukas (one representative taluka per district for seed purposes) ----
            var talukas = districts.Select(d => new Taluka { DistrictId = d.DistrictId, TalukaName = d.DistrictName + " City" }).ToList();
            context.Talukas.AddRange(talukas);
            await context.SaveChangesAsync();

            // ---- Cities ----
            var cities = districts.Zip(talukas, (d, t) => new City { DistrictId = d.DistrictId, TalukaId = t.TalukaId, CityName = d.DistrictName }).ToList();
            context.Cities.AddRange(cities);
            await context.SaveChangesAsync();

            // ---- Offices ----
            var offices = new List<Office>();
            foreach (var d in districts)
            {
                var taluka = talukas.First(t => t.DistrictId == d.DistrictId);
                var city = cities.First(c => c.DistrictId == d.DistrictId);
                offices.Add(new Office { OfficeName = $"ITI {d.DistrictName}", OfficeType = OfficeType.ITI, DistrictId = d.DistrictId, TalukaId = taluka.TalukaId, CityId = city.CityId });
                offices.Add(new Office { OfficeName = $"RDD Office {d.DistrictName}", OfficeType = OfficeType.RegionalDeputyDirector, DistrictId = d.DistrictId, TalukaId = taluka.TalukaId, CityId = city.CityId });
            }
            offices.Add(new Office { OfficeName = "Head Office, Gandhinagar", OfficeType = OfficeType.HeadOffice, DistrictId = districts.First(d => d.DistrictName == "Gandhinagar").DistrictId, TalukaId = talukas.First(t => t.DistrictId == districts.First(d => d.DistrictName == "Gandhinagar").DistrictId).TalukaId, CityId = cities.First(c => c.DistrictId == districts.First(d => d.DistrictName == "Gandhinagar").DistrictId).CityId });
            context.Offices.AddRange(offices);
            await context.SaveChangesAsync();

            // ---- Sample posts ----
            var rnd = new Random(42);
            var designationsC1 = new[] { "Regional Deputy Director", "Principal, ITI", "Assistant Director" };
            var designationsC2 = new[] { "Instructor", "Junior Clerk", "Superintendent" };
            var posts = new List<Post>();
            for (int i = 0; i < 60; i++)
            {
                var cls = rnd.Next(2) == 0 ? ClassType.Class1 : ClassType.Class2;
                var office = offices[rnd.Next(offices.Count)];
                var status = rnd.NextDouble() < 0.65 ? PostStatus.Filled : PostStatus.Vacant;
                posts.Add(new Post
                {
                    Designation = cls == ClassType.Class1 ? designationsC1[rnd.Next(3)] : designationsC2[rnd.Next(3)],
                    ClassType = cls,
                    DistrictId = office.DistrictId,
                    TalukaId = office.TalukaId,
                    CityId = office.CityId,
                    OfficeId = office.OfficeId,
                    PostType = rnd.NextDouble() < 0.75 ? PostType.Permanent : PostType.Temporary,
                    CurrentStatus = status
                });
            }
            context.Posts.AddRange(posts);
            await context.SaveChangesAsync();

            // ---- Sample employees, assigned to some of the filled posts ----
            var filledPosts = posts.Where(p => p.CurrentStatus == PostStatus.Filled).ToList();
            var employees = new List<Employee>();
            foreach (var post in filledPosts)
            {
                var dob = DateTime.Today.AddYears(-rnd.Next(28, 57)).AddDays(-rnd.Next(365));
                var appointmentDate = DateTime.Today.AddYears(-rnd.Next(0, 9)).AddDays(-rnd.Next(365));
                employees.Add(new Employee
                {
                    EmployeeName = $"Employee {post.PostId}",
                    Gender = rnd.Next(2) == 0 ? "Male" : "Female",
                    ClassType = post.ClassType,
                    Designation = post.Designation,
                    CurrentPostId = post.PostId,
                    CurrentOfficeId = post.OfficeId,
                    DistrictId = post.DistrictId,
                    //TalukaId = post.TalukaId,
                    //CityId = post.CityId,
                    CadreId = defaultCadre.CadreId,
                    DateOfBirth = dob,
                    DateOfAppointmentAtPresentPost = appointmentDate,
                    NativeDistrictId = post.DistrictId,
                    NativeTalukaId = talukas.FirstOrDefault(t => t.DistrictId == post.DistrictId)?.TalukaId,
                    MobileNumber = "9" + rnd.Next(100000000, 999999999),
                    EmailAddress = $"employee{post.PostId}@gujaratlabour.gov.in",
                    EmploymentStatus = EmploymentStatus.Active
                });
            }
            context.Employees.AddRange(employees);
            await context.SaveChangesAsync();

            // Link posts back to their occupants
            foreach (var emp in employees)
            {
                var post = posts.First(p => p.PostId == emp.CurrentPostId);
                post.OccupiedByEmployeeId = emp.EmployeeId;
                post.OccupiedSince = emp.DateOfAppointmentAtPresentPost;
            }
            await context.SaveChangesAsync();
        }
    }
}
