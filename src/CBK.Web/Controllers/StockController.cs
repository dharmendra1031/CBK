using CBK.Data.Data;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,User")]
public class StockController(AppDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(long? locationId, string? q, int page = 1)
    {
        const int pageSize = 50;
        var search = q?.Trim();
        var query = db.Stocks.AsNoTracking();

        if (locationId > 0)
            query = query.Where(x => x.LocationId == locationId);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Item.Code.Contains(search) || x.Item.EnglishName.Contains(search));

        var total = await query.CountAsync();
        var pages = Math.Max(1, (total + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, pages);

        var rows = await query.OrderBy(x => x.LocationId).ThenBy(x => x.Item.Code)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new StockRow
            {
                LocationName = x.Location.EnglishName,
                ItemCode = x.Item.Code,
                ItemName = x.Item.EnglishName,
                CategoryName = x.Item.Category.EnglishName,
                UnitCode = x.Item.Unit.Code,
                Quantity = x.Quantity
            }).ToListAsync();

        return View(new StockList
        {
            Items = rows,
            Locations = await db.Locations.AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.EnglishName)
                .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString()))
                .ToListAsync(),
            LocationId = locationId,
            Search = search,
            Page = page,
            TotalPages = pages,
            TotalCount = total
        });
    }
}
