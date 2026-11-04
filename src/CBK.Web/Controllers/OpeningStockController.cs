using CBK.Data.Data;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin")]
public class OpeningStockController(AppDbContext db, OpeningStockService openingStocks) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        const int pageSize = 25;
        var query = db.OpeningStocks.AsNoTracking();
        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (totalCount + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);

        return View(new OpeningStockList
        {
            Entries = await query.OrderByDescending(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new OpeningStockRow
                {
                    Id = x.Id,
                    EntryDate = x.EntryDate,
                    MainLocationName = x.MainLocation.EnglishName,
                    LineCount = x.Lines.Count,
                    IsPosted = x.IsPosted
                }).ToListAsync(),
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }

    [HttpGet]
    public IActionResult Create() => View(new OpeningStockForm { Lines = [new(), new(), new(), new()] });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OpeningStockForm form)
    {
        form.Id = 0;
        return await SaveDraft(form);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var entry = await db.OpeningStocks.AsNoTracking().Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.Id == id);
        if (entry is null)
            return NotFound();
        if (entry.IsPosted)
            return RedirectToAction(nameof(Index));

        var form = new OpeningStockForm
        {
            Id = entry.Id,
            EntryDate = entry.EntryDate,
            Remarks = entry.Remarks,
            Lines = entry.Lines.OrderBy(x => x.Id).Select(x => new OpeningStockLineForm
            {
                ItemCode = x.ItemCode,
                ItemName = x.ItemName,
                Quantity = x.Quantity,
                Cost = x.Cost,
                Sale = x.Sale
            }).ToList()
        };
        while (form.Lines.Count < 4) form.Lines.Add(new OpeningStockLineForm());
        return View("Create", form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, OpeningStockForm form)
    {
        if (form.Id != id)
            return BadRequest();
        return await SaveDraft(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Post(long id)
    {
        try
        {
            var (posted, error) = await openingStocks.PostAsync(id);
            TempData[posted ? "Success" : "Error"] = posted
                ? "Opening stock posted to Main Location."
                : error;
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Stock was updated by another user. Refresh and try again.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Stock could not be posted. Please retry after checking the entry.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> SaveDraft(OpeningStockForm form)
    {
        var inputErrors = EntryLineCleaner.CaptureInputErrors(ModelState);
        EntryLineCleaner.RemoveEmpty(form);
        ModelState.Clear();
        TryValidateModel(form);
        foreach (var (key, message) in inputErrors) ModelState.AddModelError(key, message);
        if (!ModelState.IsValid)
            return View("Create", form);

        try
        {
            var (_, error) = await openingStocks.SaveDraftAsync(form);
            if (error is null)
            {
                TempData["Success"] = "Opening stock draft saved. Inventory has not changed.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        return View("Create", form);
    }
}
