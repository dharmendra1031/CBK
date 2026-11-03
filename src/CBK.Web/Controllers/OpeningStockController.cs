using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin")]
public class OpeningStockController(AppDbContext db, OpeningStockService service) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        const int pageSize = 25;
        var totalCount = await db.OpeningStocks.CountAsync();
        var totalPages = Math.Max(1, (totalCount + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);

        return View(new PagedList<OpeningStock>
        {
            Items = await db.OpeningStocks.AsNoTracking()
                .OrderByDescending(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(),
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }

    [HttpGet]
    public IActionResult Create() => View(new OpeningStockForm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OpeningStockForm form)
    {
        if (ModelState.IsValid)
        {
            var (_, error) = await service.CreateDraftAsync(form);
            if (error is null)
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError(string.Empty, error);
        }
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Post(long id)
    {
        try
        {
            var error = await service.PostAsync(id);
            if (error is not null)
                TempData["Error"] = error;
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Stock changed while posting. Please review and retry.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Posting conflicted with another operation. Please review and retry.";
        }

        return RedirectToAction(nameof(Index));
    }
}
