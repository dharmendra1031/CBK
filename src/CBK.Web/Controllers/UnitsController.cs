using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin")]
public class UnitsController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Units.AsNoTracking().OrderBy(x => x.Code).ToListAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new UnitForm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UnitForm form)
    {
        if (!ModelState.IsValid)
            return View("Form", form);

        var code = form.Code.Trim().ToUpperInvariant();
        if (await db.Units.AnyAsync(x => x.Code == code))
        {
            ModelState.AddModelError(nameof(form.Code), "This unit code is already in use.");
            return View("Form", form);
        }

        db.Units.Add(new Unit
        {
            Code = code,
            Name = form.Name.Trim(),
            IsActive = form.IsActive
        });

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var unit = await db.Units.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (unit is null)
            return NotFound();

        return View("Form", new UnitForm
        {
            Id = unit.Id,
            Code = unit.Code,
            Name = unit.Name,
            IsActive = unit.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, UnitForm form)
    {
        if (id != form.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View("Form", form);

        var unit = await db.Units.FirstOrDefaultAsync(x => x.Id == id);
        if (unit is null)
            return NotFound();

        var code = form.Code.Trim().ToUpperInvariant();
        if (await db.Units.AnyAsync(x => x.Code == code && x.Id != id))
        {
            ModelState.AddModelError(nameof(form.Code), "This unit code is already in use.");
            return View("Form", form);
        }

        unit.Code = code;
        unit.Name = form.Name.Trim();
        unit.IsActive = form.IsActive;

        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
