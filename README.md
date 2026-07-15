# Transfer Management System (TMS)
Gujarat Labour, Skill Development &amp; Employment Department

Full ASP.NET Core MVC application implementing the system spec: Dashboard, Master Management,
Post Management, Resource Management, Transfer Applications, the Transfer Suggestion Engine
(rule-based decision support + drag-and-drop allocation), and a Reports placeholder.

## Stack

- ASP.NET Core MVC (.NET 8), Razor views, Bootstrap-free custom design system
- Entity Framework Core + Pomelo (MySQL)
- ASP.NET Identity (single role: `SuperAdministrator`)
- Chart.js (dashboard graphs), ClosedXML (Excel import/export)
- Three-tier architecture: Controllers → Services → Repositories → EF Core

## Prerequisites

- .NET 8 SDK
- MySQL Server 8.x
- `dotnet-ef` tool: `dotnet tool install --global dotnet-ef`

## First-time setup

1. **Create the database user/schema** (or let EF create the schema via migrations — the user/database itself still needs to exist):
   ```sql
   CREATE DATABASE tms_gujarat_labour;
   CREATE USER 'tms_app'@'%' IDENTIFIED BY 'CHANGE_ME';
   GRANT ALL PRIVILEGES ON tms_gujarat_labour.* TO 'tms_app'@'%';
   ```

2. **Set the connection string** in `appsettings.json` (production) or `appsettings.Development.json` (local dev).

3. **Restore packages and create the initial migration:**
   ```
   dotnet restore
   dotnet ef migrations add InitialCreate
   ```

4. **Run the app** — migrations apply automatically on startup (see `Program.cs` → `DbSeeder.SeedAsync`),
   which also seeds:
   - Gujarat district/taluka/city/office masters
   - ~60 sample posts and their occupying employees
   - A Super Administrator login

   ```
   dotnet run
   ```

5. **Log in** at `/Account/Login`:
   - Email: `admin@gujaratlabour.gov.in`
   - Password: `ChangeMe@2026!`

   **Change this password immediately** (via a password-reset flow you add, or directly in the
   `AspNetUsers` table using `UserManager.ChangePasswordAsync`) before any real deployment.

## Project structure

```
Controllers/     Dashboard, Masters, Posts, Resources, TransferApplications,
                 TransferSuggestion, Reports, Account, Home
Data/            ApplicationDbContext (Identity + domain tables), DbSeeder
DTOs/            Form models, filter/paging models, Transfer Suggestion contracts
Models/          Employee, Post, TransferApplication, District/Taluka/City/Office,
                 AuditLog, ApplicationUser, Enums
Repositories/    One repository per aggregate, all behind interfaces (DI-friendly, testable)
Services/        TransferSuggestionService (the rule engine), DashboardService,
                 MasterDataResolver, ExcelService
Views/           Razor views per controller, shared _Layout.cshtml + site.css design system
wwwroot/css      site.css — the "Register Navy / Ledger Paper" design system
```

## Business rules implemented

| Rule | Where |
|---|---|
| Class-1 employees only occupy Class-1 posts (and vice versa) | `TransferSuggestionService` query scope + allocation validation |
| Eligible for transfer after 5 years at current posting (configurable) | `Employee.YearsAtCurrentPost`, checked in both suggestion and allocation |
| Retirement age 58, retirement date auto-calculated | `Employee.DateOfRetirement` |
| Invalid drag-and-drop mappings rejected with a message | `TransferSuggestionController.Validate` → UI toast, re-checked at commit |
| Audit logging on Create/Update/Delete/Allocate/Import | `IAuditLogRepository`, called from every controller mutation |

## What's a placeholder vs. fully wired

- **Reports**: intentionally a placeholder — per spec, "Under Process," no development required yet.
- **Transfer Application document upload**: the `SupportingDocumentPath` field exists on the model;
  wire up actual file storage (local disk or blob storage) before relying on it in production.
- **Role model**: only `SuperAdministrator` exists, matching the current spec. The repository/service
  layer doesn't hard-code that assumption, so adding roles later is additive, not a rewrite.

## Deployment (IIS + MySQL)

1. Publish: `dotnet publish -c Release -o ./publish`
2. Install the ASP.NET Core Hosting Bundle on the IIS server.
3. Create an IIS site pointing at `./publish`, app pool set to **No Managed Code**.
4. Set the production connection string via `appsettings.json` or environment variable
   `ConnectionStrings__DefaultConnection` (safer for secrets — don't commit real credentials).
5. Ensure the app pool identity has write access to the app folder (for logs) and network access
   to the MySQL server on port 3306.
6. Migrations run automatically on startup — no manual `dotnet ef database update` needed in
   production, provided the app has permission to alter schema. If your DBA prefers manual control,
   remove the seeder's `MigrateAsync()` call and run `dotnet ef database update` from a deploy step instead.
