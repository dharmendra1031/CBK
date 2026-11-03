using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,LocationManager")]
public class CategoriesController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        const int pageSize = 25;
        var search = q?.Trim();
        var query = db.Categories.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Code.Contains(search) || x.EnglishName.Contains(search) || x.ArabicName.Contains(search));

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (totalCount + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);

        return View(new PagedList<Category>
        {
            Items = await query.OrderBy(x => x.Code)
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
    public IActionResult Create() => View("Form", new CategoryForm());

    [Authorize(Roles = "Admin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryForm form)
    {
        if (!ModelState.IsValid)
            return View("Form", form);

        var code = form.Code.Trim().ToUpperInvariant();
        if (await db.Categories.AnyAsync(x => x.Code == code))
        {
            ModelState.AddModelError(nameof(form.Code), "This code is already in use.");
            return View("Form", form);
        }

        db.Categories.Add(new Category
        {
            Code = code,
            EnglishName = form.EnglishName.Trim(),
            ArabicName = form.ArabicName.Trim(),
            IsActive = form.IsActive
        });

        await db.SaveChangesAsync();
        TempData["Success"] = "Category created.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var category = await db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (category is null)
            return NotFound();

        return View("Form", new CategoryForm
        {
            Id = category.Id,
            Code = category.Code,
            EnglishName = category.EnglishName,
            ArabicName = category.ArabicName,
            IsActive = category.IsActive
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, CategoryForm form)
    {
        if (id != form.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View("Form", form);

        var category = await db.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (category is null)
            return NotFound();

        var code = form.Code.Trim().ToUpperInvariant();
        if (await db.Categories.AnyAsync(x => x.Code == code && x.Id != id))
        {
            ModelState.AddModelError(nameof(form.Code), "This code is already in use.");
            return View("Form", form);
        }

        category.Code = code;
        category.EnglishName = form.EnglishName.Trim();
        category.ArabicName = form.ArabicName.Trim();
        category.IsActive = form.IsActive;

        await db.SaveChangesAsync();
        TempData["Success"] = "Category updated.";
        return RedirectToAction(nameof(Index));
    }
}
