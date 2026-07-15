using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TMS.Web.Models;

namespace TMS.Web.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<District> Districts => Set<District>();
        public DbSet<Region> Regions => Set<Region>();
        public DbSet<Taluka> Talukas => Set<Taluka>();
        public DbSet<City> Cities => Set<City>();
        public DbSet<Office> Offices => Set<Office>();
        public DbSet<Cadre> Cadres => Set<Cadre>();
        public DbSet<OfficeEmp> OfficeEmps => Set<OfficeEmp>();

        public DbSet<Employee> Employees => Set<Employee>();
        public DbSet<Post> Posts => Set<Post>();
        public DbSet<PostEmp> PostEmps => Set<PostEmp>();
        public DbSet<TransferApplication> TransferApplications => Set<TransferApplication>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<TransferDraftAllocation> TransferDraftAllocations => Set<TransferDraftAllocation>();
        public DbSet<TransferSuggestionSessionSettings> TransferSuggestionSessionSettings => Set<TransferSuggestionSessionSettings>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ---- Masters ----
            modelBuilder.Entity<District>(e =>
            {
                e.HasKey(x => x.DistrictId);
                e.Property(x => x.DistrictName).IsRequired().HasMaxLength(100);
                e.HasIndex(x => x.DistrictName).IsUnique();
                e.HasOne(x => x.Region).WithMany().HasForeignKey(x => x.RegionId).OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<Region>(e =>
            {
                e.HasKey(x => x.RegionId);
                e.Property(x => x.RegionName).IsRequired().HasMaxLength(150);
                e.HasIndex(x => x.RegionName).IsUnique();
            });

            modelBuilder.Entity<Taluka>(e =>
            {
                e.HasKey(x => x.TalukaId);
                e.Property(x => x.TalukaName).IsRequired().HasMaxLength(100);
                e.HasOne(x => x.District).WithMany().HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => new { x.DistrictId, x.TalukaName }).IsUnique();
            });

            modelBuilder.Entity<City>(e =>
            {
                e.HasKey(x => x.CityId);
                e.Property(x => x.CityName).IsRequired().HasMaxLength(100);
                e.HasOne(x => x.District).WithMany().HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Taluka).WithMany().HasForeignKey(x => x.TalukaId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Office>(e =>
            {
                e.HasKey(x => x.OfficeId);
                e.Property(x => x.OfficeName).IsRequired().HasMaxLength(150);
                e.HasOne(x => x.District).WithMany().HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Taluka).WithMany().HasForeignKey(x => x.TalukaId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.City).WithMany().HasForeignKey(x => x.CityId).OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Cadre>(e =>
            {
                e.HasKey(x => x.CadreId);
                e.Property(x => x.CadreName).IsRequired().HasMaxLength(150);
                e.HasIndex(x => x.CadreName).IsUnique();
            });

            modelBuilder.Entity<OfficeEmp>(e =>
            {
                e.HasKey(x => x.OfficeEmpId);
                e.Property(x => x.OfficeName).IsRequired().HasMaxLength(150);
                e.HasOne(x => x.District).WithMany().HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Taluka).WithMany().HasForeignKey(x => x.TalukaId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.City).WithMany().HasForeignKey(x => x.CityId).OnDelete(DeleteBehavior.Restrict);
            });

            // ---- Employee ----
            modelBuilder.Entity<Employee>(e =>
            {
                e.HasKey(x => x.EmployeeId);
                e.Property(x => x.EmployeeName).IsRequired().HasMaxLength(150);
                e.HasOne(x => x.CurrentPost).WithMany().HasForeignKey(x => x.CurrentPostId).OnDelete(DeleteBehavior.SetNull);
                e.HasOne(x => x.CurrentOffice).WithMany().HasForeignKey(x => x.CurrentOfficeId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.CurrentOfficeEmp).WithMany().HasForeignKey(x => x.CurrentOfficeEmpId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.District).WithMany().HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Taluka).WithMany().HasForeignKey(x => x.TalukaId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.City).WithMany().HasForeignKey(x => x.CityId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Cadre).WithMany().HasForeignKey(x => x.CadreId).OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(x => x.ClassType);
                e.HasIndex(x => x.DistrictId);
                e.HasIndex(x => x.EmploymentStatus);
                e.HasIndex(x => x.CadreId);
            });

            // ---- Post ----
            modelBuilder.Entity<Post>(e =>
            {
                e.HasKey(x => x.PostId);
                e.Property(x => x.Designation).IsRequired().HasMaxLength(150);
                e.HasOne(x => x.District).WithMany().HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Taluka).WithMany().HasForeignKey(x => x.TalukaId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.City).WithMany().HasForeignKey(x => x.CityId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Office).WithMany().HasForeignKey(x => x.OfficeId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.OccupiedBy).WithMany().HasForeignKey(x => x.OccupiedByEmployeeId).OnDelete(DeleteBehavior.SetNull);
                e.HasOne(x => x.AdditionalChargeEmployee).WithMany().HasForeignKey(x => x.AdditionalChargeEmployeeId).OnDelete(DeleteBehavior.SetNull);
                e.HasIndex(x => new { x.ClassType, x.CurrentStatus });
                e.HasIndex(x => x.DistrictId);
                e.HasIndex(x => x.OfficeId);
            });

            // ---- PostEmp (Post Management for Employment Cadre — separate table, own
            // OfficeEmp master, no ITI-specific fields) ----
            modelBuilder.Entity<PostEmp>(e =>
            {
                e.HasKey(x => x.PostEmpId);
                e.Property(x => x.Designation).IsRequired().HasMaxLength(200);
                e.HasOne(x => x.District).WithMany().HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.Taluka).WithMany().HasForeignKey(x => x.TalukaId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.City).WithMany().HasForeignKey(x => x.CityId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.OfficeEmp).WithMany().HasForeignKey(x => x.OfficeEmpId).OnDelete(DeleteBehavior.Restrict);
                e.HasOne(x => x.OccupiedBy).WithMany().HasForeignKey(x => x.OccupiedByEmployeeId).OnDelete(DeleteBehavior.SetNull);
                e.HasIndex(x => new { x.ClassType, x.CurrentStatus });
                e.HasIndex(x => x.DistrictId);
                e.HasIndex(x => x.OfficeEmpId);
            });

            // ---- TransferApplication ----
            modelBuilder.Entity<TransferApplication>(e =>
            {
                e.HasKey(x => x.ApplicationId);
                e.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
                e.HasIndex(x => new { x.EmployeeId, x.Status });
            });

            // ---- AuditLog ----
            modelBuilder.Entity<AuditLog>(e =>
            {
                e.HasKey(x => x.AuditLogId);
                e.HasIndex(x => x.TimestampUtc);
                e.HasIndex(x => new { x.EntityName, x.EntityId });
            });

            // ---- TransferDraftAllocation (staging table — deliberately has no FK
            // relationship to Employee/Post, so it can never constrain or touch them) ----
            modelBuilder.Entity<TransferDraftAllocation>(e =>
            {
                e.HasKey(x => x.DraftId);
                e.HasIndex(x => new { x.CreatedByUserId, x.SessionName, x.SequenceOrder });
            });

            // ---- TransferSuggestionSessionSettings (one row per user + session name) ----
            modelBuilder.Entity<TransferSuggestionSessionSettings>(e =>
            {
                e.HasKey(x => x.SessionSettingsId);
                e.HasIndex(x => new { x.UserId, x.SessionName }).IsUnique();
            });
        }
    }
}
