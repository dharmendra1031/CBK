using System.Data;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using CBK.Web.Services;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin")]
public class LocationsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        const int pageSize = 25;
        var search = q?.Trim();
        var query = db.Locations.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var code = search.StartsWith("LOC", StringComparison.OrdinalIgnoreCase)
                ? search[3..]
                : search;
            if (long.TryParse(code, out var id))
                query = query.Where(x => x.Id == id || (x.EnglishName.Contains(search) || x.ArabicName.Contains(search)));
            else
                query = query.Where(x => (x.EnglishName.Contains(search) || x.ArabicName.Contains(search)));
        }

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (totalCount + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);

        return View(new PagedList<Location>
        {
            Items = await query.OrderBy(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(),
            Search = search,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new LocationForm
        {
            DepartmentIds = await db.Departments.Where(x => x.IsActive).Select(x => x.Id).ToListAsync()
        };
        return await ShowFormAsync(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LocationForm form)
    {
        if (!ModelState.IsValid) return await ShowFormAsync(form);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await ValidateDepartmentsAsync(form, []);
        if (!ModelState.IsValid) return await ShowFormAsync(form);
        if (form.IsMain)
        {
            var previousMains = await db.Locations.Where(x => x.IsMain).ToListAsync();
            if (await HasOpenLocationInventoryAsync(previousMains.Select(x => x.Id).ToArray()))
            {
                ModelState.AddModelError(nameof(form.IsMain), "Resolve stock and open inventory transactions before changing the Main Location.");
                return await ShowFormAsync(form);
            }
            foreach (var previous in previousMains)
                previous.IsMain = false;

            await db.SaveChangesAsync();
        }

        var location = new Location
        {
            EnglishName = form.EnglishName.Trim(),
            ArabicName = form.ArabicName.Trim(),
            IsMain = form.IsMain,
            IsActive = form.IsActive || form.IsMain
        };

        db.Locations.Add(location);
        await db.SaveChangesAsync();
        db.BranchDepartments.AddRange(form.DepartmentIds.Distinct().Select(id => new BranchDepartment
        {
            LocationId = location.Id, DepartmentId = id
        }));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "Location created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var location = await db.Locations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (location is null)
            return NotFound();

        return await ShowFormAsync(new LocationForm
        {
            Id = location.Id,
            EnglishName = location.EnglishName,
            ArabicName = location.ArabicName,
            IsMain = location.IsMain,
            IsActive = location.IsActive,
            DepartmentIds = await db.BranchDepartments.Where(x => x.LocationId == id && x.IsActive)
                .Select(x => x.DepartmentId).ToListAsync()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, LocationForm form)
    {
        if (id != form.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return await ShowFormAsync(form);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var location = await db.Locations.FirstOrDefaultAsync(x => x.Id == id);
        if (location is null)
            return NotFound();

        if (location.IsMain && !form.IsMain)
        {
            ModelState.AddModelError(nameof(form.IsMain), "Select another main location before removing this one.");
            return await ShowFormAsync(form);
        }

        if (!form.IsActive && !form.IsMain && await HasOpenLocationInventoryAsync([id]))
        {
            ModelState.AddModelError(nameof(form.IsActive), "A location with stock or open inventory transactions cannot be disabled.");
            return await ShowFormAsync(form);
        }

        var mappings = await db.BranchDepartments.Where(x => x.LocationId == id).ToListAsync();
        await ValidateDepartmentsAsync(form, mappings.Where(x => x.IsActive).Select(x => x.DepartmentId).ToArray());
        var selected = form.DepartmentIds.Distinct().ToArray();
        var disabling = mappings.Where(x => x.IsActive &&
            (!selected.Contains(x.DepartmentId) || (!form.IsActive && !form.IsMain)))
            .Select(x => x.Id).ToArray();
        if (await DepartmentMappingGuard.HasOpenInventoryAsync(db, disabling))
            ModelState.AddModelError(nameof(form.DepartmentIds), DepartmentMappingGuard.Error);
        if (!ModelState.IsValid) return await ShowFormAsync(form);

        if (form.IsMain)
        {
            var previousMains = await db.Locations
                .Where(x => x.IsMain && x.Id != id)
                .ToListAsync();
            if (!location.IsMain && await HasOpenLocationInventoryAsync(previousMains.Select(x => x.Id).Append(id).ToArray()))
            {
                ModelState.AddModelError(nameof(form.IsMain), "Resolve stock and open inventory transactions before changing the Main Location.");
                return await ShowFormAsync(form);
            }
            foreach (var previous in previousMains)
                previous.IsMain = false;

            await db.SaveChangesAsync();
        }

        location.EnglishName = form.EnglishName.Trim();
        location.ArabicName = form.ArabicName.Trim();
        location.IsMain = form.IsMain;
        location.IsActive = form.IsActive || form.IsMain;
        foreach (var mapping in mappings)
            mapping.IsActive = selected.Contains(mapping.DepartmentId);
        db.BranchDepartments.AddRange(selected.Except(mappings.Select(x => x.DepartmentId))
            .Select(departmentId => new BranchDepartment { LocationId = id, DepartmentId = departmentId }));

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "Location updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> HasOpenLocationInventoryAsync(long[] locationIds)
    {
        if (locationIds.Length == 0) return false;
        return await db.Stocks.AnyAsync(x => locationIds.Contains(x.LocationId) && x.Quantity != 0)
            || await db.OpeningStocks.AnyAsync(x => locationIds.Contains(x.MainLocationId) && !x.IsPosted)
            || await db.StockTransfers.AnyAsync(x => (locationIds.Contains(x.FromLocationId) || locationIds.Contains(x.ToLocationId)) &&
                (x.Status == "Pending Approval" || x.Status == "Approved"))
            || await db.StockAdjustments.AnyAsync(x => locationIds.Contains(x.LocationId) &&
                (x.Status == "Pending Approval" || x.Status == "Approved"));
    }

    private async Task ValidateDepartmentsAsync(LocationForm form, long[] existing)
    {
        var selected = form.DepartmentIds.Distinct().ToArray();
        if (await db.Departments.CountAsync(x => selected.Contains(x.Id) &&
            (x.IsActive || existing.Contains(x.Id))) != selected.Length)
            ModelState.AddModelError(nameof(form.DepartmentIds), "Select an active department.");
    }

    private async Task<IActionResult> ShowFormAsync(LocationForm form)
    {
        if (form.Id == 0) ViewData["NextLocationCode"] = await NextLocationCodeAsync();
        var existing = await db.BranchDepartments.AsNoTracking()
            .Where(x => x.LocationId == form.Id && x.IsActive).Select(x => x.DepartmentId).ToArrayAsync();
        var selected = form.DepartmentIds.ToHashSet();
        var departments = await db.Departments.AsNoTracking()
            .Where(x => x.IsActive || existing.Contains(x.Id)).OrderBy(x => x.EnglishName).ToListAsync();
        var arabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        ViewData["Departments"] = departments.Select(x => new SelectListItem
        {
            Value = x.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Text = arabic ? x.ArabicName : x.EnglishName,
            Selected = selected.Contains(x.Id)
        }).ToList();
        return View("Form", form);
    }

    private async Task<string> NextLocationCodeAsync()
    {
        var lastId = await db.Locations.MaxAsync(x => (long?)x.Id) ?? 0;
        return $"LOC{lastId + 1:D3}";
    }
}
