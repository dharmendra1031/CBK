using System.Data;
using CBK.Data.Data;
using CBK.Web.Services;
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
        var query = db.Departments.AsNoTracking().Include(x => x.BranchDepartments).ThenInclude(x => x.Location).AsQueryable();
        if (locationId.HasValue)
            query = query.Where(x => x.BranchDepartments.Any(m => m.IsActive && m.LocationId == locationId.Value));
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Code.Contains(search) || x.EnglishName.Contains(search)
                || x.ArabicName.Contains(search) || x.BranchDepartments.Any(m => m.IsActive &&
                    (m.Location.EnglishName.Contains(search) || m.Location.ArabicName.Contains(search))));

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (totalCount + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);
        ViewData["LocationId"] = locationId;
        await LoadLocationsAsync(locationId.HasValue ? new[] { locationId.Value } : Array.Empty<long>(), includeInactive: true);
        ViewData["Locations"] = new SelectList((IEnumerable<SelectListItem>)ViewData["Locations"]!, "Value", "Text", locationId?.ToString());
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
    public async Task<IActionResult> Create() => await ShowFormAsync(new DepartmentForm
    {
        LocationIds = await db.Locations.Where(x => x.IsActive).Select(x => x.Id).ToListAsync()
    });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DepartmentForm form)
    {
        form.Id = 0;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var result = await SaveAsync(new Department(), form);
        if (result is RedirectToActionResult) await transaction.CommitAsync();
        return result;
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var department = await db.Departments.AsNoTracking().Include(x => x.BranchDepartments).SingleOrDefaultAsync(x => x.Id == id);
        if (department is null) return NotFound();
        return await ShowFormAsync(new DepartmentForm
        {
            Id = department.Id,
            Code = department.Code,
            EnglishName = department.EnglishName,
            ArabicName = department.ArabicName,
            LocationIds = department.BranchDepartments.Where(m => m.IsActive).Select(m => m.LocationId).ToList(),
            IsActive = department.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, DepartmentForm form)
    {
        if (id != form.Id) return BadRequest();
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var department = await db.Departments.Include(x => x.BranchDepartments).SingleOrDefaultAsync(x => x.Id == id);
        if (department is null) return NotFound();
        var result = await SaveAsync(department, form);
        if (result is RedirectToActionResult) await transaction.CommitAsync();
        return result;
    }

    private async Task<IActionResult> SaveAsync(Department department, DepartmentForm form)
    {
        if (!ModelState.IsValid) return await ShowFormAsync(form);
        var selected = form.LocationIds.Distinct().ToArray();
        var existing = department.BranchDepartments.Where(m => m.IsActive).Select(m => m.LocationId).ToArray();

        var code = form.Code.Trim().ToUpperInvariant();
        if (await db.Departments.AnyAsync(x => x.Code == code && x.Id != department.Id))
            ModelState.AddModelError(nameof(form.Code), "This code is already in use.");

        var validCount = await db.Locations.CountAsync(x => selected.Contains(x.Id) &&
            (x.IsActive || existing.Contains(x.Id)));
        if (validCount != selected.Length)
            ModelState.AddModelError(nameof(form.LocationIds), "Select an active location.");

        var disabling = department.BranchDepartments.Where(m => m.IsActive &&
            (!form.IsActive || !selected.Contains(m.LocationId))).Select(m => m.Id).ToArray();
        if (await DepartmentMappingGuard.HasOpenInventoryAsync(db, disabling))
            ModelState.AddModelError(nameof(form.LocationIds), DepartmentMappingGuard.Error);
        if (!ModelState.IsValid) return await ShowFormAsync(form);

        var creating = department.Id == 0;
        department.Code = code;
        department.EnglishName = form.EnglishName.Trim();
        department.ArabicName = form.ArabicName.Trim();
        foreach (var mapping in department.BranchDepartments)
            mapping.IsActive = selected.Contains(mapping.LocationId);
        foreach (var locationId in selected.Except(department.BranchDepartments.Select(m => m.LocationId)))
            department.BranchDepartments.Add(new BranchDepartment { LocationId = locationId });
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
            return await ShowFormAsync(form);
        }
        TempData["Success"] = creating ? "Department created." : "Department updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> ShowFormAsync(DepartmentForm form)
    {
        await LoadLocationsAsync(form.LocationIds);
        return View("Form", form);
    }

    private async Task LoadLocationsAsync(IReadOnlyCollection<long> selectedIds, bool includeInactive = false)
    {
        var ids = selectedIds.ToArray();
        var locations = await db.Locations.AsNoTracking()
            .Where(x => includeInactive || x.IsActive || ids.Contains(x.Id))
            .OrderBy(x => x.EnglishName).ToListAsync();
        var arabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        ViewData["Locations"] = locations.Select(x => new SelectListItem
        {
            Value = x.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Text = x.Code + " - " + (arabic ? x.ArabicName : x.EnglishName),
            Selected = ids.Contains(x.Id)
        }).ToList();
    }
}
