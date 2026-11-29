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
    public async Task<IActionResult> Index(int page = 1, string? status = null, DateTime? from = null, DateTime? to = null)
    {
        const int pageSize = 25;
        var query = db.OpeningStocks.AsNoTracking();
        status = status is "Draft" or "Posted" ? status : null;
        ViewData["Status"] = status;
        ViewData["From"] = from?.ToString("yyyy-MM-dd");
        ViewData["To"] = to?.ToString("yyyy-MM-dd");
        if (status is not null) query = query.Where(x => x.IsPosted == (status == "Posted"));
        if (from.HasValue) query = query.Where(x => x.EntryDate >= from.Value.Date);
        if (to.HasValue) query = query.Where(x => x.EntryDate.Date <= to.Value.Date);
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
    public async Task<IActionResult> Details(long id)
    {
        var entry = await db.OpeningStocks.AsNoTracking()
            .Include(x => x.MainLocation).Include(x => x.Lines).ThenInclude(x => x.Item).ThenInclude(x => x!.Unit)
            .SingleOrDefaultAsync(x => x.Id == id);
        return entry is null ? NotFound() : View(entry);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadMainLocationAsync();
        return View(new OpeningStockForm { Lines = [new(), new(), new(), new()] });
    }

    private async Task LoadMainLocationAsync() =>
        ViewData["MainLocationName"] = await db.Locations.AsNoTracking()
            .Where(x => x.IsMain && x.IsActive).Select(x => x.EnglishName).SingleOrDefaultAsync();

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
            return RedirectToAction(nameof(Details), new { id });
        await LoadMainLocationAsync();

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
    public async Task<IActionResult> Discard(long id)
    {
        try
        {
            var error = await openingStocks.DiscardDraftAsync(id);
            if (error is null)
            {
                TempData["Success"] = "Opening stock draft discarded. Inventory has not changed.";
                return RedirectToAction(nameof(Index));
            }
            TempData["Error"] = error;
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Stock was updated by another user. Refresh and try again.";
        }
        return RedirectToAction(nameof(Details), new { id });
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

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<IActionResult> SaveDraft(OpeningStockForm form)
    {
        await LoadMainLocationAsync();
        var inputErrors = EntryLineCleaner.CaptureInputErrors(ModelState);
        EntryLineCleaner.RemoveEmpty(form);
        ModelState.Clear();
        TryValidateModel(form);
        foreach (var (key, message) in inputErrors) ModelState.AddModelError(key, message);
        if (!ModelState.IsValid)
            return View("Create", form);

        try
        {
            var (id, error) = await openingStocks.SaveDraftAsync(form);
            if (error is null)
            {
                TempData["Success"] = "Opening stock draft saved. Inventory has not changed.";
                return RedirectToAction(nameof(Details), new { id });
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
