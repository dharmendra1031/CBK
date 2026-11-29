using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin")]
public class DepartmentsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, long? locationId, int page = 1)
    {
        const int pageSize = 25;
        var search = q?.Trim();
        var query = db.Departments.AsNoTracking().Include(x => x.Location).AsQueryable();
        if (locationId.HasValue)
            query = query.Where(x => x.LocationId == locationId.Value);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Code.Contains(search) || x.EnglishName.Contains(search)
                || x.ArabicName.Contains(search) || x.Location.EnglishName.Contains(search)
                || x.Location.ArabicName.Contains(search));

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (totalCount + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);
        ViewData["LocationId"] = locationId;
        await LoadLocationsAsync(locationId, includeInactive: true);
        return View(new PagedList<Department>
        {
            Items = await query.OrderBy(x => x.Code).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(),
            Search = search,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }

    [HttpGet]
    public Task<IActionResult> Create() => ShowFormAsync(new DepartmentForm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DepartmentForm form)
    {
        form.Id = 0;
        return await SaveAsync(new Department(), form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var department = await db.Departments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (department is null) return NotFound();
        return await ShowFormAsync(new DepartmentForm
        {
            Id = department.Id,
            Code = department.Code,
            EnglishName = department.EnglishName,
            ArabicName = department.ArabicName,
            LocationId = department.LocationId,
            IsActive = department.IsActive
        }, department.LocationId);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, DepartmentForm form)
    {
        if (id != form.Id) return BadRequest();
        var department = await db.Departments.SingleOrDefaultAsync(x => x.Id == id);
        if (department is null) return NotFound();
        return await SaveAsync(department, form);
    }

    private async Task<IActionResult> SaveAsync(Department department, DepartmentForm form)
    {
        var currentLocationId = department.Id == 0 ? (long?)null : department.LocationId;
        if (!ModelState.IsValid) return await ShowFormAsync(form, currentLocationId);

        var code = form.Code.Trim().ToUpperInvariant();
        if (await db.Departments.AnyAsync(x => x.Code == code && x.Id != department.Id))
            ModelState.AddModelError(nameof(form.Code), "This code is already in use.");

        var location = await db.Locations.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == form.LocationId);
        if (location is null || (!location.IsActive && (form.IsActive || currentLocationId != location.Id)))
            ModelState.AddModelError(nameof(form.LocationId), "Select an active location.");

        if (!ModelState.IsValid) return await ShowFormAsync(form, currentLocationId);

        var creating = department.Id == 0;
        department.Code = code;
        department.EnglishName = form.EnglishName.Trim();
        department.ArabicName = form.ArabicName.Trim();
        department.LocationId = location!.Id;
        department.IsActive = form.IsActive;
        if (creating) db.Departments.Add(department);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            db.Entry(department).State = EntityState.Detached;
            if (!await db.Departments.AnyAsync(x => x.Code == code && x.Id != form.Id)) throw;
            ModelState.AddModelError(nameof(form.Code), "This code is already in use.");
            return await ShowFormAsync(form, currentLocationId);
        }
        TempData["Success"] = creating ? "Department created." : "Department updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> ShowFormAsync(DepartmentForm form, long? currentLocationId = null)
    {
        await LoadLocationsAsync(form.LocationId, currentLocationId);
        return View("Form", form);
    }

    private async Task LoadLocationsAsync(long? selectedId, long? currentLocationId = null, bool includeInactive = false)
    {
        var locations = await db.Locations.AsNoTracking()
            .Where(x => includeInactive || x.IsActive || x.Id == currentLocationId)
            .OrderBy(x => x.EnglishName).ToListAsync();
        var arabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        ViewData["Locations"] = new SelectList(locations.Select(x => new
        {
            x.Id,
            Name = x.Code + " - " + (arabic ? x.ArabicName : x.EnglishName)
        }), "Id", "Name", selectedId);
    }
}
