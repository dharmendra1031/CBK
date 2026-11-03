using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin")]
public class CategoriesController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Categories.AsNoTracking().OrderBy(x => x.Code).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new CategoryForm());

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
        return RedirectToAction(nameof(Index));
    }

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
        return RedirectToAction(nameof(Index));
    }
}
