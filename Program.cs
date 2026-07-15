using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TMS.Web.Data;
using TMS.Web.Models;
using TMS.Web.Repositories;
using TMS.Web.Services;
using MySqlConnector;

var builder = WebApplication.CreateBuilder(args);

// ---- MVC ----
builder.Services.AddControllersWithViews();

// ---- EF Core (MySQL via Pomelo) ----
//var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
//    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found in appsettings.json.");
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

Console.WriteLine(connectionString);

try
{
    using var conn = new MySqlConnection(connectionString);
    conn.Open();
    Console.WriteLine("CONNECTED SUCCESSFULLY");
}
catch (Exception ex)
{
    Console.WriteLine(ex.ToString());
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

// ---- ASP.NET Identity ----
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequireUppercase = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

   // options.Cookie.Path = "/TMS";

    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// ---- Antiforgery: allow the drag-and-drop UI to send the token via a request header ----
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "RequestVerificationToken";
   // options.Cookie.Path = "/TMS";
});

// ---- Repositories ----
builder.Services.AddScoped<IMasterRepository, MasterRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IPostRepository, PostRepository>();
builder.Services.AddScoped<ITransferApplicationRepository, TransferApplicationRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<ITransferDraftRepository, TransferDraftRepository>();
builder.Services.AddScoped<ITransferSuggestionSessionRepository, TransferSuggestionSessionRepository>();
builder.Services.AddScoped<IPostEmpRepository, PostEmpRepository>();

// ---- Services ----
builder.Services.AddScoped<IMasterDataResolver, MasterDataResolver>();
builder.Services.AddScoped<ITransferSuggestionService, TransferSuggestionService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IExcelService, ExcelService>();
builder.Services.AddScoped<ITransferSuggestionService, TransferSuggestionService>();

var app = builder.Build();

// ---- Seed database on startup (masters, sample data, Super Administrator account) ----
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    await DbSeeder.SeedAsync(context, userManager, roleManager);
}

//app.UsePathBase("/TMS");
// ---- Middleware pipeline ----
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
