using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin")]
public class BrandsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Brands.AsNoTracking().OrderBy(x => x.Code).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new BrandForm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BrandForm form)
    {
        if (!ModelState.IsValid)
            return View("Form", form);

        var code = form.Code.Trim().ToUpperInvariant();
        if (await db.Brands.AnyAsync(x => x.Code == code))
        {
            ModelState.AddModelError(nameof(form.Code), "This code is already in use.");
            return View("Form", form);
        }

        db.Brands.Add(new Brand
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
        var brand = await db.Brands.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (brand is null)
            return NotFound();

        return View("Form", new BrandForm
        {
            Id = brand.Id,
            Code = brand.Code,
            EnglishName = brand.EnglishName,
            ArabicName = brand.ArabicName,
            IsActive = brand.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, BrandForm form)
    {
        if (id != form.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View("Form", form);

        var brand = await db.Brands.FirstOrDefaultAsync(x => x.Id == id);
        if (brand is null)
            return NotFound();

        var code = form.Code.Trim().ToUpperInvariant();
        if (await db.Brands.AnyAsync(x => x.Code == code && x.Id != id))
        {
            ModelState.AddModelError(nameof(form.Code), "This code is already in use.");
            return View("Form", form);
        }

        brand.Code = code;
        brand.EnglishName = form.EnglishName.Trim();
        brand.ArabicName = form.ArabicName.Trim();
        brand.IsActive = form.IsActive;

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
