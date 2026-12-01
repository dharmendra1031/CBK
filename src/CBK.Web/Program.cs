using System.Globalization;
using Microsoft.AspNetCore.Localization;
using CBK.Data.Data;
using CBK.Data.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Oracle.EntityFrameworkCore.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
var provider = builder.Configuration["Database:Provider"] ?? "SqlServer";

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var cultures = new[] { new CultureInfo("en"), new CultureInfo("ar") };
    options.DefaultRequestCulture = new RequestCulture("en");
    options.SupportedCultures = cultures;
    options.SupportedUICultures = cultures;
    options.RequestCultureProviders.Clear();
    options.RequestCultureProviders.Add(new CookieRequestCultureProvider());
});
builder.Services.AddScoped<CBK.Web.Filters.LocalizedValidationFilter>();
builder.Services.AddControllersWithViews(options => options.Filters.AddService<CBK.Web.Filters.LocalizedValidationFilter>())
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(CBK.Web.SharedResource)));
builder.Services.AddScoped<CBK.Web.Services.PurchaseOrderService>();
builder.Services.AddSingleton<CBK.Web.Services.PurchaseOrderDocuments>();
builder.Services.AddScoped<CBK.Web.Services.StockMovementService>();
builder.Services.AddScoped<CBK.Web.Services.OpeningStockService>();
builder.Services.AddScoped<CBK.Web.Services.ReceivingService>();
builder.Services.AddScoped<CBK.Web.Services.StockTransferService>();
builder.Services.AddScoped<CBK.Web.Services.StockAdjustmentService>();
builder.Services.AddScoped<CBK.Web.Services.ReportService>();
builder.Services.AddScoped<CBK.Web.Services.PurchaseOrderPrintService>();
builder.Services.AddScoped<CBK.Web.Services.StockAdjustmentPrintService>();
builder.Services.AddScoped<CBK.Web.Services.ReportPdfService>();
builder.Services.AddScoped<CBK.Web.Services.LocationAccess>();
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
    options.MimeTypes = ["text/css", "text/javascript", "application/javascript"];
});
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlServer(
            builder.Configuration.GetConnectionString("SqlServer"),
            sql => sql.MigrationsAssembly("CBK.Migrations.SqlServer"));
    }
    else if (provider.Equals("Oracle", StringComparison.OrdinalIgnoreCase))
    {
        options.UseOracle(
            builder.Configuration.GetConnectionString("Oracle"),
            oracle => oracle.UseOracleSQLCompatibility(OracleSQLCompatibility.DatabaseVersion19)
                .MigrationsAssembly("CBK.Migrations.Oracle"));
    }
    else
    {
        throw new InvalidOperationException($"Unsupported database provider: {provider}");
    }
});

builder.Services.AddIdentity<AppUser, AppRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 10;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";
    // Preserve Identity stamp validation; reject existing non-admin sessions too.
    var validateIdentity = options.Events.OnValidatePrincipal;
    options.Events.OnValidatePrincipal = async context =>
    {
        await validateIdentity(context);
        if (context.Principal?.Identity?.IsAuthenticated == true && !context.Principal.IsInRole("Admin"))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseResponseCompression();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        // Layout assets use asp-append-version, so a new release changes their URLs.
        if (context.Context.Request.Query.ContainsKey("v") &&
            (context.File.Name.EndsWith(".css", StringComparison.OrdinalIgnoreCase) ||
             context.File.Name.EndsWith(".js", StringComparison.OrdinalIgnoreCase)))
        {
            context.Context.Response.Headers.CacheControl = "public,max-age=31536000,immutable";
        }
    }
});
app.UseRequestLocalization();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

if (app.Configuration.GetValue<bool>("Database:ApplyMigrations"))
{
    using var scope = app.Services.CreateScope();
    var database = scope.ServiceProvider.GetRequiredService<AppDbContext>().Database;
    if (!database.GetMigrations().Any())
        throw new InvalidOperationException($"No database migrations are available for {provider}.");
    await database.MigrateAsync();
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (await db.Database.CanConnectAsync())
    {
        var initialUnits = new[] { (Code: "CTN", Name: "Carton"), (Code: "PKT", Name: "Packet"), (Code: "PCS", Name: "Piece") };
        var existingCodes = await db.Units.Select(x => x.Code).ToListAsync();
        foreach (var (code, name) in initialUnits)
        {
            if (!existingCodes.Contains(code, StringComparer.OrdinalIgnoreCase))
                db.Units.Add(new CBK.Data.Models.Unit { Code = code, Name = name });
        }
        await db.SaveChangesAsync();

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        foreach (var name in new[] { "Admin", "LocationManager", "DepartmentUser" })
        {
            if (await roles.RoleExistsAsync(name)) continue;
            var roleResult = await roles.CreateAsync(new AppRole { Name = name });
            if (!roleResult.Succeeded)
                throw new InvalidOperationException("Could not initialize application roles.");
        }

        // Existing User accounts are disabled until an Admin assigns locations.
        // Viewer accounts are disabled rather than silently promoted.
        foreach (var oldRoleName in new[] { "User", "Viewer" })
        {
            var oldRole = await roles.FindByNameAsync(oldRoleName);
            if (oldRole is null) continue;

            foreach (var user in await users.GetUsersInRoleAsync(oldRoleName))
            {
                if (!await users.IsInRoleAsync(user, "Admin"))
                {
                    if (oldRoleName == "User" && !await users.IsInRoleAsync(user, "LocationManager"))
                    {
                        var assignResult = await users.AddToRoleAsync(user, "LocationManager");
                        if (!assignResult.Succeeded)
                            throw new InvalidOperationException("Could not migrate existing user role.");
                    }

                    var enableLockout = await users.SetLockoutEnabledAsync(user, true);
                    if (!enableLockout.Succeeded)
                        throw new InvalidOperationException("Could not enable account lockout.");

                    var lockResult = await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
                    if (!lockResult.Succeeded)
                        throw new InvalidOperationException("Could not disable legacy account.");
                }

                var removeResult = await users.RemoveFromRoleAsync(user, oldRoleName);
                if (!removeResult.Succeeded)
                    throw new InvalidOperationException("Could not remove legacy role.");
                await users.UpdateSecurityStampAsync(user);
            }

            var deleteResult = await roles.DeleteAsync(oldRole);
            if (!deleteResult.Succeeded)
                throw new InvalidOperationException("Could not retire legacy role.");
        }
    }
}

var adminEmail = app.Configuration["BootstrapAdmin:Email"];
var adminPassword = app.Configuration["BootstrapAdmin:Password"];

if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
{
    using var scope = app.Services.CreateScope();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

    var admin = await users.FindByEmailAsync(adminEmail);
    if (admin is null)
    {
        admin = new AppUser { UserName = adminEmail, Email = adminEmail, EmailConfirmed = true };
        var result = await users.CreateAsync(admin, adminPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(x => x.Description)));
    }

    if (!await users.IsInRoleAsync(admin, "Admin"))
    {
        var result = await users.AddToRoleAsync(admin, "Admin");
        if (!result.Succeeded)
            throw new InvalidOperationException("Could not assign the Admin role.");
    }
}

app.Run();
