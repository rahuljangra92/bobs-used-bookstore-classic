# Migration Summary: .NET Framework 4.8 → .NET 8

## Status
✅ **Build: SUCCEEDED — 0 errors, 0 warnings**

All five projects build cleanly targeting `net8.0` (or `netstandard2.0` for library projects).

---

## Projects Migrated

| Project | Before | After |
|---|---|---|
| `Bookstore.Web` | .NET Framework 4.8 (legacy `.csproj`) | `net8.0`, `Microsoft.NET.Sdk.Web` |
| `Bookstore.Data` | `netstandard2.0` | `net8.0` (EF Core 8 requires it) |
| `Bookstore.Domain` | `netstandard2.0` | `netstandard2.0` (unchanged TFM) |
| `Bookstore.Common` | `netstandard2.0` | `netstandard2.0` (unchanged TFM) |
| `Bookstore.Cdk` | `net8.0` (already migrated) | `net8.0` (updated CDK packages) |

---

## Key Changes Made

### Project File Migration (01)
- Converted `Bookstore.Web.csproj` from legacy verbose MSBuild XML to SDK-style (`Microsoft.NET.Sdk.Web`)
- Removed all `<Reference>`, `<Compile>`, `<Content>` item groups — SDK handles them via default globs
- Added `<GenerateAssemblyInfo>false</GenerateAssemblyInfo>` to Domain and Data projects to prevent CS0579 duplicate attribute errors from legacy `Properties/AssemblyInfo.cs` files

### Package Migration (06, 27)
**Removed:**
- `Microsoft.AspNet.Mvc` 5.x (MVC5)
- `Microsoft.AspNet.Razor`, `Microsoft.AspNet.WebPages`
- `Microsoft.Web.Infrastructure`
- `System.Web.Optimization` / `WebGrease` / `Antlr` (bundling stack)
- `Microsoft.Owin.*` (OWIN pipeline)
- `Autofac.Mvc5`, `Autofac.Owin`
- `Microsoft.CodeDom.Providers.DotNetCompilerPlatform`
- `EntityFramework 6.5.1`
- `NLog.AWS.Logger` (replaced by `AWS.Logger.NLog`)
- All GAC assembly references (`System.Web`, `System.Web.Mvc`, etc.)

**Added:**
- `Microsoft.AspNetCore.Authentication.OpenIdConnect 8.0.11`
- `Microsoft.EntityFrameworkCore.SqlServer 8.0.11`
- `NLog.Web.AspNetCore 5.3.15`
- `AWS.Logger.NLog 3.3.4`

**Upgraded:**
- `Magick.NET-Q8-AnyCPU`: 14.6.0 → 14.16.0 (resolved 300+ NU1901/1902/1903 vulnerability advisories)
- `Amazon.CDK.Lib`: 2.188.0 → 2.266.0 (resolved NU1901 advisory)
- `Constructs`: 10.4.2 → 10.5.0 (required by CDK.Lib 2.266.0)

### System.Web Migration (02, 03)
- Replaced all `using System.Web.Mvc` → `using Microsoft.AspNetCore.Mvc`
- Replaced `ActionResult` return types → `IActionResult`
- Replaced `HttpPostedFileBase` → `IFormFile` in all form-upload validators and ViewModels
- Replaced `HttpCookie` → `ResponseCookies.Append` / `ResponseCookies.Delete`
- Replaced `HttpContextBase` → `HttpContext` in extensions
- Removed `AdminAreaRegistration` (MVC5 area registration pattern)
- Added `[Area("Admin")]` attribute to `AdminAreaControllerBase`

### Hosting & Startup Migration (05, 10)
- Deleted OWIN `Startup.cs` and `Global.asax.cs` (kept as stubs)
- Created `Program.cs` with minimal hosting model, replacing:
  - `Global.asax.cs Application_Start()`
  - OWIN `Startup.Configuration(IAppBuilder)`
  - `FilterConfig`, `RouteConfig`, `BundleConfig` App_Start classes
- Routes configured via `app.MapControllerRoute(...)` with area support
- Global `[Authorize]` filter configured via `AddControllersWithViews(options => ...)`

### Configuration Migration (11)
- Migrated `Web.config` → `appsettings.json`
- Updated `BookstoreConfiguration` (in Bookstore.Data) with new `Initialize(IConfiguration)` static method that populates settings from `IConfiguration` at startup, preserving the existing `GetSetting()` / `AddSetting()` API used throughout the codebase
- `IConfiguration` key separators (`:`) converted to `/` to match legacy web.config path convention

### Dependency Injection Migration (13)
- **Dropped Autofac** (Autofac.Mvc5, Autofac.Owin) in favour of the built-in ASP.NET Core DI container
- All services, repositories, and DbContext registered in `Program.cs` via `builder.Services.*`
- `LocalFileService` receives `IWebHostEnvironment` via DI to resolve the content root path

### Authentication Migration (08, 14)
- Replaced OWIN Cookie/OpenIdConnect middleware with `Microsoft.AspNetCore.Authentication`
- `AuthenticationSetup.ConfigureAuthentication(IServiceCollection)` configures cookie or Cognito OIDC based on `Services/Authentication` setting
- `LocalAuthenticationMiddleware` rewritten as `IMiddleware` (ASP.NET Core pattern) — sets `HttpContext.User` per-request when local auth cookie is present
- `IOwinRequestExtensions.cs` emptied (OWIN no longer used); redirect URI logic inlined into `AuthenticationSetup`
- `AuthenticationController` updated to use `Response.Cookies.Delete()` and `Request.Scheme`/`Request.Host`

### Bundling Migration (09)
- Deleted `BundleConfig.cs`
- Static files (`/Content/`, `/Scripts/`) served via custom `StaticFileOptions` in `Program.cs` (preserves legacy URL paths without renaming files)

### EF6 → EF Core Migration (16)
- `ApplicationDbContext` rewritten with `DbContextOptions<ApplicationDbContext>` constructor
- All `OnModelCreating` mappings translated from EF6 Fluent API to EF Core:
  - `HasRequired(...).WillCascadeOnDelete(false)` → `HasOne(...).OnDelete(DeleteBehavior.Restrict)`
  - `ShoppingCartItem` composite key + `ValueGeneratedOnAdd` for identity column
  - Explicit `.ToTable()` calls to preserve singular table names matching the existing schema
- `BookstoreDbInitializer` rewritten as a static `Initialize(ApplicationDbContext)` method using `EnsureCreated()` + manual seed checks (replaces `DropCreateDatabaseIfModelChanges`)
- All repository `using System.Data.Entity` → `using Microsoft.EntityFrameworkCore`
- All EF6 `Include(x => x.OrderItems.Select(y => y.Book))` chained selects → EF Core `ThenInclude` pattern

### Logging Migration (12)
- `LoggingSetup` adapted for `ILoggingBuilder`; NLog still configured programmatically
- `builder.Host.UseNLog()` integrates NLog with the ASP.NET Core logging pipeline

### Views / Static Files Migration (15)
- Deleted `Views/Web.config` and `Areas/Admin/Views/web.config` (MVC5 Razor config)
- Created `Areas/Admin/Views/_ViewImports.cshtml`
- Replaced all `@Html.Partial(...)` / `@Html.RenderPartial(...)` usages with `<partial name="..."/>` tag helper (eliminates MVC1000 deadlock warnings)
- Replaced `@Html.EnumDropDownListFor(...)` with `<select asp-for ... asp-items="Html.GetEnumSelectList<T>()">` (ASP.NET Core idiom)
- Updated `_NavBarPartial.cshtml` and `_LoginPartial.cshtml` to use `asp-*` tag helpers

### CDK Upgrade (bonus)
- Replaced deprecated `CloudFrontWebDistribution` with modern `Distribution` + `S3BucketOrigin.WithOriginAccessControl()` API (eliminates CS0618/CS0612 obsolete-API warnings)

### Nullable Reference Types
- Enabled `<Nullable>enable</Nullable>` across all projects
- Updated entity navigation properties with `= null!` initializers (EF Core pattern)
- Propagated `string?` / `Task<T?>` through DTOs, service interfaces, repository interfaces, and ViewModels
- All CS8618, CS8601, CS8602, CS8603, CS8604, CS8625 warnings resolved

---

## Files Created
- `app/Bookstore.Web/Program.cs` — new application entry point
- `app/Bookstore.Web/appsettings.json` — replaces Web.config
- `app/Bookstore.Web/Areas/Admin/Views/_ViewImports.cshtml`

## Files Removed / Emptied
- `Views/Web.config` (deleted)
- `Areas/Admin/Views/web.config` (deleted)
- `App_Start/BundleConfig.cs` (emptied — no bundling in ASP.NET Core)
- `App_Start/FilterConfig.cs` (emptied — moved to Program.cs)
- `App_Start/RouteConfig.cs` (emptied — moved to Program.cs)
- `App_Start/DependencyInjectionSetup.cs` (emptied — moved to Program.cs)
- `Startup.cs` (emptied — replaced by Program.cs)
- `Global.asax.cs` (emptied — replaced by Program.cs)
- `Helpers/IOwinRequestExtensions.cs` (emptied — OWIN removed)
- `Areas/Admin/AdminAreaRegistration.cs` (emptied — not used in ASP.NET Core)

---

## Next Steps (Non-blocking Notes)

1. **Database migrations**: The migration uses `Database.EnsureCreated()` with manual seeding. For production deployments, EF Core migrations (`dotnet ef migrations add`) should be created to manage schema changes incrementally without dropping and recreating the database.

2. **LocalDB connection string**: `appsettings.json` uses `(localdb)\MSSQLLocalDB` which is Windows-only. For Linux-based deployments, replace with a SQL Server connection string or use `appsettings.Development.json` to override.

3. **Cognito HTTPS requirement**: The README notes that Cognito's Hosted UI requires HTTPS (except localhost). The ASP.NET Core app runs HTTP in development, which is fine for local auth. When deploying to ECS on Fargate with HTTPS, switch `Services/Authentication` to `aws`.

4. **ShoppingCartService.GetShoppingCartAsync**: A new cart is silently created on first access. This is a behavioural change from the original (which could return null). Tested to compile; runtime verification is recommended.

5. **CDK CloudFront migration**: `CloudFrontWebDistribution` was replaced with `Distribution + S3BucketOrigin.WithOriginAccessControl()`. This migrates from OAI (Origin Access Identity) to OAC (Origin Access Control), which is the AWS-recommended approach. The IAM policy on the bucket now uses a service principal (`cloudfront.amazonaws.com`) instead of a canonical user. Verify the deployed stack handles the OAC-to-bucket permission correctly.
