using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin")]
public class SuppliersController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.Suppliers.AsNoTracking().OrderBy(x => x.Id).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new SupplierForm());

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
        return RedirectToAction(nameof(Index));
    }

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
        return RedirectToAction(nameof(Index));
    }
}
