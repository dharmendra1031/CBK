using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,LocationManager")]
public class SuppliersController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        const int pageSize = 25;
        var search = q?.Trim();
        var query = db.Suppliers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            if (long.TryParse(search, out var id))
                query = query.Where(x => x.Id == id || (x.EnglishName.Contains(search) || x.ArabicName.Contains(search)
                || (x.Mobile != null && x.Mobile.Contains(search))));
            else
                query = query.Where(x => (x.EnglishName.Contains(search) || x.ArabicName.Contains(search)
                || (x.Mobile != null && x.Mobile.Contains(search))));
        }

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (totalCount + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);

        return View(new PagedList<Supplier>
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

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public IActionResult Create() => View("Form", new SupplierForm());

    [Authorize(Roles = "Admin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SupplierForm form)
    {
        if (!ModelState.IsValid)
            return View("Form", form);

        db.Suppliers.Add(new Supplier
        {
            EnglishName = form.EnglishName.Trim(),
            ArabicName = form.ArabicName.Trim(),
            Mobile = form.Mobile?.Trim(),
            Email = form.Email?.Trim(),
            IsActive = form.IsActive
        });

        await db.SaveChangesAsync();
        TempData["Success"] = "Supplier created.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var supplier = await db.Suppliers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (supplier is null)
            return NotFound();

        return View("Form", new SupplierForm
        {
            Id = supplier.Id,
            EnglishName = supplier.EnglishName,
            ArabicName = supplier.ArabicName,
            Mobile = supplier.Mobile,
            Email = supplier.Email,
            IsActive = supplier.IsActive
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, SupplierForm form)
    {
        if (id != form.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View("Form", form);

        var supplier = await db.Suppliers.FirstOrDefaultAsync(x => x.Id == id);
        if (supplier is null)
            return NotFound();

        supplier.EnglishName = form.EnglishName.Trim();
        supplier.ArabicName = form.ArabicName.Trim();
        supplier.Mobile = form.Mobile?.Trim();
        supplier.Email = form.Email?.Trim();
        supplier.IsActive = form.IsActive;

        await db.SaveChangesAsync();
        TempData["Success"] = "Supplier updated.";
        return RedirectToAction(nameof(Index));
    }
}
