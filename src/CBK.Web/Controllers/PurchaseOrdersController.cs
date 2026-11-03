using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,User")]
public class PurchaseOrdersController(AppDbContext db, PurchaseOrderService orders) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? q, int page = 1)
    {
        const int pageSize = 25;
        var search = q?.Trim();
        var query = db.PurchaseOrders.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.PoNumber.Contains(search) || x.Supplier.EnglishName.Contains(search));

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (totalCount + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);

        return View(new PurchaseOrderList
        {
            Orders = await query.OrderByDescending(x => x.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new PurchaseOrderRow
                {
                    Id = x.Id,
                    PoNumber = x.PoNumber,
                    PoDate = x.PoDate,
                    SupplierName = x.Supplier.EnglishName,
                    LineCount = x.Lines.Count,
                    Status = x.Status
                }).ToListAsync(),
            Search = search,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new PurchaseOrderForm { Lines = [new()] };
        await LoadSuppliers(form);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PurchaseOrderForm form)
    {
        if (form.Lines.Count == 0)
            ModelState.AddModelError(nameof(form.Lines), "Add at least one item.");

        if (ModelState.IsValid)
        {
            var (id, error) = await orders.CreateAsync(form);
            if (error is null)
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError(string.Empty, error);
        }

        await LoadSuppliers(form);
        return View(form);
    }

    private async Task LoadSuppliers(PurchaseOrderForm form)
    {
        form.Suppliers = await db.Suppliers.AsNoTracking()
            .Where(x => x.IsActive || x.Id == form.SupplierId)
            .OrderBy(x => x.EnglishName)
            .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString()))
            .ToListAsync();
    }
}
