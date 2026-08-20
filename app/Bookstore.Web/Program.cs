using BobsBookstoreClassic.Data;
using Bookstore.Data;
using Bookstore.Data.FileServices;
using Bookstore.Data.ImageResizeService;
using Bookstore.Data.ImageValidationServices;
using Bookstore.Data.Repositories;
using Bookstore.Domain;
using Bookstore.Domain.Addresses;
using Bookstore.Domain.Books;
using Bookstore.Domain.Carts;
using Bookstore.Domain.Customers;
using Bookstore.Domain.Offers;
using Bookstore.Domain.Orders;
using Bookstore.Domain.ReferenceData;
using Bookstore.Web;
using Bookstore.Web.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using NLog;
using NLog.Web;
using Amazon.S3;
using Amazon.Rekognition;

// Early init of NLog to capture startup errors
var logger = LogManager.Setup().LoadConfigurationFromAppSettings().GetCurrentClassLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // --- Configuration ---
    // Initialize BookstoreConfiguration from IConfiguration FIRST so all
    // GetSetting() calls in subsequent setup steps succeed.
    BookstoreConfiguration.Initialize(builder.Configuration);

    // Pull any additional settings from AWS SSM Parameter Store when configured.
    ConfigurationSetup.ConfigureConfiguration();

    // --- Logging ---
    LoggingSetup.ConfigureLogging(builder.Logging);
    builder.Host.UseNLog();

    // --- MVC ---
    builder.Services.AddControllersWithViews(options =>
    {
        // Require authentication by default; use [AllowAnonymous] to opt out.
        options.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter());
    });

    // --- Database ---
    var connectionString = BookstoreConfiguration.GetConnectionString("BookstoreDatabaseConnection")
        ?? builder.Configuration.GetConnectionString("BookstoreDatabaseConnection")
        ?? throw new InvalidOperationException("Database connection string 'BookstoreDatabaseConnection' not found.");

    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(connectionString));

    // --- Domain services ---
    builder.Services.AddScoped<IBookService, BookService>();
    builder.Services.AddScoped<IOrderService, OrderService>();
    builder.Services.AddScoped<IReferenceDataService, ReferenceDataService>();
    builder.Services.AddScoped<IOfferService, OfferService>();
    builder.Services.AddScoped<ICustomerService, CustomerService>();
    builder.Services.AddScoped<IAddressService, AddressService>();
    builder.Services.AddScoped<IShoppingCartService, ShoppingCartService>();
    builder.Services.AddScoped<IImageResizeService, ImageResizeService>();
    builder.Services.AddScoped(typeof(IPaginatedList<>), typeof(PaginatedList<>));

    // --- Repositories ---
    builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
    builder.Services.AddScoped<IAddressRepository, AddressRepository>();
    builder.Services.AddScoped<IBookRepository, BookRepository>();
    builder.Services.AddScoped<IOfferRepository, OfferRepository>();
    builder.Services.AddScoped<IShoppingCartRepository, ShoppingCartRepository>();
    builder.Services.AddScoped<IOrderRepository, OrderRepository>();
    builder.Services.AddScoped<IReferenceDataRepository, ReferenceDataRepository>();

    // --- File service ---
    if (BookstoreConfiguration.GetSetting("Services/FileService") == "aws")
    {
        builder.Services.AddSingleton<IAmazonS3, AmazonS3Client>();
        builder.Services.AddScoped<IFileService, S3FileService>();
    }
    else
    {
        builder.Services.AddScoped<IFileService>(sp =>
        {
            var env = sp.GetRequiredService<IWebHostEnvironment>();
            var contentPath = Path.Combine(env.ContentRootPath, "Content");
            return new LocalFileService(contentPath);
        });
    }

    // --- Image validation service ---
    if (BookstoreConfiguration.GetSetting("Services/ImageValidationService") == "aws")
    {
        builder.Services.AddSingleton<IAmazonRekognition, AmazonRekognitionClient>();
        builder.Services.AddScoped<IImageValidationService, RekognitionImageValidationService>();
    }
    else
    {
        builder.Services.AddScoped<IImageValidationService, LocalImageValidationService>();
    }

    // --- Authentication ---
    AuthenticationSetup.ConfigureAuthentication(builder.Services);

    // Local auth middleware must be resolvable from DI (IMiddleware pattern).
    if (BookstoreConfiguration.GetSetting("Services/Authentication") != "aws")
    {
        builder.Services.AddScoped<LocalAuthenticationMiddleware>();
    }

    builder.Services.AddHttpContextAccessor();

    // =====================================================================
    var app = builder.Build();
    // =====================================================================

    // Seed / ensure database is created
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        BookstoreDbInitializer.Initialize(dbContext);
    }

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
    }

    // Serve wwwroot static files
    app.UseStaticFiles();

    // Also serve legacy Content/ and Scripts/ directories (MVC5-style paths)
    var contentDir = Path.Combine(app.Environment.ContentRootPath, "Content");
    if (Directory.Exists(contentDir))
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(contentDir),
            RequestPath = "/Content"
        });
    }

    var scriptsDir = Path.Combine(app.Environment.ContentRootPath, "Scripts");
    if (Directory.Exists(scriptsDir))
    {
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(scriptsDir),
            RequestPath = "/Scripts"
        });
    }

    app.UseRouting();

    app.UseAuthentication();

    // Local authentication middleware runs after UseAuthentication
    if (BookstoreConfiguration.GetSetting("Services/Authentication") != "aws")
    {
        app.UseMiddleware<LocalAuthenticationMiddleware>();
    }

    app.UseAuthorization();

    // Area route must come before the default route
    app.MapControllerRoute(
        name: "areas",
        pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");

    app.Run();
}
catch (Exception ex)
{
    logger.Error(ex, "Application start-up failed");
    throw;
}
finally
{
    LogManager.Shutdown();
}
