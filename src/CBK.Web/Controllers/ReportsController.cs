using System.Security.Claims;
using CBK.Data.Data;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,LocationManager,DepartmentUser")]
public class ReportsController(AppDbContext db, LocationAccess access, ReportService reports,
    ReportPdfService printer) : Controller
{
    private static readonly IReadOnlyDictionary<string, string> ReportNames =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["stock"] = "Stock Report",
            ["opening"] = "Opening Stock Report",
            ["purchase"] = "Purchase Order Report",
            ["receiving"] = "Receiving Report",
            ["transfer"] = "Transfer Report",
            ["location"] = "Location-wise Stock",
            ["supplier"] = "Supplier-wise Purchase"
        };

    [HttpGet]
    public async Task<IActionResult> Print(string type, [FromQuery] ReportFilters filters)
    {
        if (string.IsNullOrWhiteSpace(type) || !ReportNames.ContainsKey(type)) return NotFound();
        if (filters.FromDate > filters.ToDate) return BadRequest("From date must not be after To date.");
        type = type.ToLowerInvariant();
        var isAdmin = User.IsInRole("Admin");
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var mainAccess = isAdmin || (!User.IsInRole("DepartmentUser") && await access.CanReceiveAsync(userId));
        if ((type is "opening" or "purchase" or "receiving" or "supplier") && !mainAccess)
            return Forbid();
        var departments = !isAdmin && User.IsInRole("DepartmentUser") ? await access.AssignedDepartmentIdsAsync(userId) : null;
        var assigned = isAdmin ? null : departments is not null ? await access.BranchIdsForDepartmentsAsync(departments) : await access.AssignedIdsAsync(userId);
        var table = await reports.GenerateAsync(type, filters, assigned, isAdmin ? null : userId, departments);
        var language = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar"
            ? "ar" : "en";
        var pdf = printer.Render(type, language, table, filters);
        Response.Headers.ContentDisposition = $"inline; filename=\"{type}-report.pdf\"";
        return File(pdf, "application/pdf");
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var isAdmin = User.IsInRole("Admin");
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        ViewData["CanUseMain"] = isAdmin || (!User.IsInRole("DepartmentUser") && await access.CanReceiveAsync(userId));
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Detail(string type, [FromQuery] ReportFilters filters, bool generate = false)
    {
        if (string.IsNullOrWhiteSpace(type) || !ReportNames.TryGetValue(type, out var name))
            return NotFound();

        type = type.ToLowerInvariant();
        var isAdmin = User.IsInRole("Admin");
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var departments = !isAdmin && User.IsInRole("DepartmentUser") ? await access.AssignedDepartmentIdsAsync(userId) : null;
        var assigned = isAdmin ? null : departments is not null ? await access.BranchIdsForDepartmentsAsync(departments) : await access.AssignedIdsAsync(userId);
        var mainAccess = isAdmin || (!User.IsInRole("DepartmentUser") && await access.CanReceiveAsync(userId));
        if ((type is "opening" or "purchase" or "receiving" or "supplier") && !mainAccess)
            return Forbid();

        string? error = null;
        ReportTable? table = null;
        if (generate)
        {
            if (filters.FromDate > filters.ToDate)
                error = "From date must not be after To date.";
            else
                table = await reports.GenerateAsync(type, filters, assigned, isAdmin ? null : userId, departments);
        }

        var locations = db.Locations.AsNoTracking().Where(x => x.IsActive);
        if (assigned is not null) locations = locations.Where(x => assigned.Contains(x.Id));
        return View(new ReportDetailModel
        {
            Type = type,
            Title = name,
            Filters = filters,
            Table = table,
            Error = error,
            Locations = await locations.OrderBy(x => x.EnglishName)
                .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString())).ToListAsync(),
            Departments = await db.BranchDepartments.AsNoTracking()
                .Where(x => (assigned == null || assigned.Contains(x.LocationId)) && (departments == null || departments.Contains(x.Id)))
                .OrderBy(x => x.Location.EnglishName).ThenBy(x => x.Department.EnglishName)
                .Select(x => new SelectListItem(x.Location.EnglishName + " / " + x.Department.EnglishName, x.Id.ToString())).ToListAsync(),
            SourceLocations = await db.Locations.AsNoTracking().Where(x => x.IsMain)
                .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString())).ToListAsync(),
            Suppliers = await db.Suppliers.AsNoTracking().OrderBy(x => x.EnglishName)
                .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString())).ToListAsync(),
            Categories = await db.Categories.AsNoTracking().OrderBy(x => x.EnglishName)
                .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString())).ToListAsync(),
            Brands = await db.Brands.AsNoTracking().OrderBy(x => x.EnglishName)
                .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString())).ToListAsync()
        });
    }
}
