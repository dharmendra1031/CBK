using System.Data;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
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
        ViewData["NextLocationCode"] = await NextLocationCodeAsync();
        return View("Form", new LocationForm());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LocationForm form)
    {
        if (!ModelState.IsValid)
        {
            ViewData["NextLocationCode"] = await NextLocationCodeAsync();
            return View("Form", form);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (form.IsMain)
        {
            var previousMains = await db.Locations.Where(x => x.IsMain).ToListAsync();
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

        return View("Form", new LocationForm
        {
            Id = location.Id,
            EnglishName = location.EnglishName,
            ArabicName = location.ArabicName,
            IsMain = location.IsMain,
            IsActive = location.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, LocationForm form)
    {
        if (id != form.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View("Form", form);

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var location = await db.Locations.FirstOrDefaultAsync(x => x.Id == id);
        if (location is null)
            return NotFound();

        if (location.IsMain && !form.IsMain)
        {
            ModelState.AddModelError(nameof(form.IsMain), "Select another main location before removing this one.");
            return View("Form", form);
        }

        if (form.IsMain)
        {
            var previousMains = await db.Locations
                .Where(x => x.IsMain && x.Id != id)
                .ToListAsync();
            foreach (var previous in previousMains)
                previous.IsMain = false;

            await db.SaveChangesAsync();
        }

        location.EnglishName = form.EnglishName.Trim();
        location.ArabicName = form.ArabicName.Trim();
        location.IsMain = form.IsMain;
        location.IsActive = form.IsActive || form.IsMain;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "Location updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string> NextLocationCodeAsync()
    {
        var lastId = await db.Locations.MaxAsync(x => (long?)x.Id) ?? 0;
        return $"LOC{lastId + 1:D3}";
    }
}
