using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,LocationManager,DepartmentUser")]
public class ItemsController(AppDbContext db, LocationAccess access) : Controller
{
    [Authorize(Roles = "Admin,LocationManager")]
    public async Task<IActionResult> Index(string? q, int page = 1, string mode = "code")
    {
        const int pageSize = 50;
        var search = q?.Trim();
        var query = db.Items.AsNoTracking();

        var searchMode = mode == "anywhere" ? "anywhere" : "code";
        if (!string.IsNullOrWhiteSpace(search))
        {
            if (searchMode == "code")
            {
                var code = search.ToUpperInvariant();
                query = query.Where(x => x.Code.StartsWith(code));
            }
            else
            {
                query = query.Where(x => x.Code.Contains(search)
                    || x.EnglishName.Contains(search)
                    || (x.ArabicName != null && x.ArabicName.Contains(search)));
            }
        }

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (totalCount + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);

        return View(new ItemIndexModel
        {
            Items = await query.OrderBy(x => x.Code)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new ItemRow
                {
                    Id = x.Id,
                    Code = x.Code,
                    EnglishName = x.EnglishName,
                    ArabicName = x.ArabicName,
                    CategoryName = x.Category.EnglishName,
                    BrandName = x.Brand != null ? x.Brand.EnglishName : null,
                    UnitCode = x.Unit.Code,
                    IsActive = x.IsActive
                })
                .ToListAsync(),
            Search = search,
            SearchMode = searchMode,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }

    [HttpGet]
    public async Task<IActionResult> Lookup(string? q, string? code, long? locationId = null, long? branchDepartmentId = null)
    {
        if (locationId is > 0 && !await access.CanAccessScopeAsync(User, locationId.Value, branchDepartmentId))
            return Forbid();
        if (!User.IsInRole("Admin") && User.IsInRole("DepartmentUser") && locationId is not > 0 &&
            (!long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ||
                (await access.AssignedDepartmentIdsAsync(id)).Length == 0))
            return Forbid();

        if (branchDepartmentId.HasValue && !await db.BranchDepartments.AnyAsync(x => x.Id == branchDepartmentId && x.LocationId == locationId && x.IsActive && x.Department.IsActive && x.Location.IsActive))
            return BadRequest();

        var query = db.Items.AsNoTracking().Where(x => x.IsActive);
        var search = q?.Trim();

        if (!string.IsNullOrWhiteSpace(code))
        {
            var itemCode = code.Trim().ToUpperInvariant();
            query = query.Where(x => x.Code == itemCode);
        }
        else if (!string.IsNullOrWhiteSpace(search))
        {
            var searchCode = search.ToUpperInvariant();
            query = query.Where(x => x.Code.Contains(searchCode) ||
                x.EnglishName.Contains(search) ||
                (x.ArabicName != null && x.ArabicName.Contains(search)));
        }

        var items = await query.OrderBy(x => x.Code).Take(30)
            .Select(x => new
            {
                x.Id,
                x.Code,
                x.EnglishName,
                x.ArabicName,
                Unit = x.Unit.Code
            }).ToListAsync();

        var itemIds = items.Select(x => x.Id).ToArray();
        var stockQuery = db.Stocks.AsNoTracking().Where(x => x.BranchDepartmentId == branchDepartmentId && itemIds.Contains(x.ItemId));
        stockQuery = locationId is > 0
            ? stockQuery.Where(x => x.LocationId == locationId && x.Location.IsActive)
            : stockQuery.Where(x => x.Location.IsMain && x.Location.IsActive);
        var stock = await stockQuery.ToDictionaryAsync(x => x.ItemId, x => x.Quantity);

        return Json(items.Select(x => new
        {
            x.Code, x.EnglishName, x.ArabicName, x.Unit,
            AvailableStock = stock.GetValueOrDefault(x.Id)
        }));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new ItemForm();
        await LoadLookups(form);
        return View("Form", form);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ItemForm form)
    {
        if (ModelState.IsValid)
        {
            await ValidateReferences(form);
            var code = form.Code.Trim().ToUpperInvariant();
            if (await db.Items.AnyAsync(x => x.Code == code))
                ModelState.AddModelError(nameof(form.Code), "This item code is already in use.");
        }

        if (!ModelState.IsValid)
        {
            await LoadLookups(form);
            return View("Form", form);
        }

        db.Items.Add(new Item
        {
            Code = form.Code.Trim().ToUpperInvariant(),
            EnglishName = form.EnglishName.Trim(),
            ArabicName = form.ArabicName?.Trim(),
            CategoryId = form.CategoryId,
            BrandId = form.BrandId,
            UnitId = form.UnitId,
            IsActive = form.IsActive
        });

        await db.SaveChangesAsync();
        TempData["Success"] = "Item created.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var item = await db.Items.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (item is null)
            return NotFound();

        var form = new ItemForm
        {
            Id = item.Id,
            Code = item.Code,
            EnglishName = item.EnglishName,
            ArabicName = item.ArabicName,
            CategoryId = item.CategoryId,
            BrandId = item.BrandId,
            UnitId = item.UnitId,
            IsActive = item.IsActive
        };

        await LoadLookups(form);
        return View("Form", form);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, ItemForm form)
    {
        if (id != form.Id)
            return BadRequest();

        var item = await db.Items.FirstOrDefaultAsync(x => x.Id == id);
        if (item is null)
            return NotFound();

        if (ModelState.IsValid)
        {
            await ValidateReferences(form, item);
            var code = form.Code.Trim().ToUpperInvariant();
            if (await db.Items.AnyAsync(x => x.Code == code && x.Id != id))
                ModelState.AddModelError(nameof(form.Code), "This item code is already in use.");
        }

        if (!ModelState.IsValid)
        {
            await LoadLookups(form);
            return View("Form", form);
        }

        item.Code = form.Code.Trim().ToUpperInvariant();
        item.EnglishName = form.EnglishName.Trim();
        item.ArabicName = form.ArabicName?.Trim();
        item.CategoryId = form.CategoryId;
        item.BrandId = form.BrandId;
        item.UnitId = form.UnitId;
        item.IsActive = form.IsActive;

        await db.SaveChangesAsync();
        TempData["Success"] = "Item updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateReferences(ItemForm form, Item? existing = null)
    {
        var oldCategoryId = existing?.CategoryId;
        var oldUnitId = existing?.UnitId;
        var oldBrandId = existing?.BrandId;

        if (!await db.Categories.AnyAsync(x =>
                x.Id == form.CategoryId && (x.IsActive || x.Id == oldCategoryId)))
        {
            ModelState.AddModelError(nameof(form.CategoryId), "Select an active category.");
        }

        if (!await db.Units.AnyAsync(x =>
                x.Id == form.UnitId && (x.IsActive || x.Id == oldUnitId)))
        {
            ModelState.AddModelError(nameof(form.UnitId), "Select an active unit.");
        }

        if (form.BrandId.HasValue &&
            !await db.Brands.AnyAsync(x =>
                x.Id == form.BrandId.Value && (x.IsActive || x.Id == oldBrandId)))
        {
            ModelState.AddModelError(nameof(form.BrandId), "Select an active brand.");
        }
    }

    private async Task LoadLookups(ItemForm form)
    {
        var categories = await db.Categories.AsNoTracking()
            .Where(x => x.IsActive || x.Id == form.CategoryId)
            .OrderBy(x => x.EnglishName)
            .Select(x => new { x.Id, x.Code, x.EnglishName })
            .ToListAsync();

        var brands = await db.Brands.AsNoTracking()
            .Where(x => x.IsActive || x.Id == form.BrandId)
            .OrderBy(x => x.EnglishName)
            .Select(x => new { x.Id, x.Code, x.EnglishName })
            .ToListAsync();

        var units = await db.Units.AsNoTracking()
            .Where(x => x.IsActive || x.Id == form.UnitId)
            .OrderBy(x => x.Code)
            .Select(x => new { x.Id, x.Code })
            .ToListAsync();

        form.Categories = categories
            .Select(x => new SelectListItem($"{x.Code} - {x.EnglishName}", x.Id.ToString()))
            .ToList();

        form.Brands = brands
            .Select(x => new SelectListItem($"{x.Code} - {x.EnglishName}", x.Id.ToString()))
            .ToList();

        form.Units = units
            .Select(x => new SelectListItem(x.Code, x.Id.ToString()))
            .ToList();
    }
}
