using System.Security.Claims;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,LocationManager")]
public class ReceivingsController(AppDbContext db, ReceivingService service, LocationAccess access) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null)
    {
        if (!await HasMainLocationAccess()) return Forbid();

        const int pageSize = 25;
        var query = db.Receivings.AsNoTracking();
        status = status is "Draft" or "Posted" ? status : null;
        ViewData["Status"] = status;
        if (status is not null) query = query.Where(x => x.IsPosted == (status == "Posted"));
        var total = await query.CountAsync();
        var pages = Math.Max(1, (total + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, pages);

        return View(new PagedList<ReceivingRow>
        {
            Items = await query
                .OrderByDescending(x => x.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new ReceivingRow
                {
                    Id = x.Id,
                    ReceivingDate = x.ReceivingDate,
                    PoNumber = x.PurchaseOrder != null ? x.PurchaseOrder.PoNumber : "—",
                    Type = x.PurchaseOrderId.HasValue ? "PO" : "Direct",
                    IsPosted = x.IsPosted
                }).ToListAsync(),
            Page = page,
            TotalPages = pages,
            TotalCount = total
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(long id)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        var receiving = await db.Receivings.AsNoTracking()
            .Include(x => x.Supplier).Include(x => x.PurchaseOrder).ThenInclude(x => x!.Supplier)
            .Include(x => x.Lines).ThenInclude(x => x.Item).ThenInclude(x => x!.Unit)
            .Include(x => x.Lines).ThenInclude(x => x.PurchaseOrderDetail).ThenInclude(x => x!.Item).ThenInclude(x => x.Unit)
            .SingleOrDefaultAsync(x => x.Id == id);
        if (receiving is null) return NotFound();
        if (!receiving.IsPosted)
            ViewData["MainLocationName"] = await db.Locations.AsNoTracking()
                .Where(x => x.IsMain && x.IsActive).Select(x => x.EnglishName).SingleOrDefaultAsync();
        return View(receiving);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        var draft = await db.Receivings.AsNoTracking().Include(x => x.PurchaseOrder)
            .Include(x => x.Lines).ThenInclude(x => x.Item)
            .SingleOrDefaultAsync(x => x.Id == id);
        if (draft is null) return NotFound();
        if (draft.IsPosted) return RedirectToAction(nameof(Details), new { id });
        ViewData["DraftId"] = id;
        if (draft.PurchaseOrder is not null)
        {
            var form = await service.LoadPurchaseOrderAsync(draft.PurchaseOrder.PoNumber);
            if (form is null) return NotFound();
            form.ReceivingDate = draft.ReceivingDate;
            form.Remarks = draft.Remarks;
            foreach (var line in form.Lines)
            {
                var saved = draft.Lines.SingleOrDefault(x => x.PurchaseOrderDetailId == line.PurchaseOrderDetailId);
                if (saved is null) continue;
                line.Quantity = saved.Quantity;
                line.Cost = saved.Cost;
                line.Sale = saved.Sale;
            }
            return View("Create", form);
        }

        var direct = new DirectReceivingForm
        {
            SupplierId = draft.SupplierId ?? 0,
            ReceivingDate = draft.ReceivingDate,
            Remarks = draft.Remarks,
            Lines = draft.Lines.Select(x => new DirectReceivingLineForm
            {
                ItemCode = x.Item?.Code ?? string.Empty, Quantity = x.Quantity, Cost = x.Cost, Sale = x.Sale
            }).ToList()
        };
        await LoadSuppliers(direct);
        return View("Direct", direct);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Discard(long id)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        try
        {
            var error = await service.DiscardDraftAsync(id);
            if (error is null)
            {
                TempData["Success"] = "Receiving draft discarded. Stock has not changed.";
                return RedirectToAction(nameof(Index));
            }
            TempData["Error"] = error;
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Receiving conflicted with another posting. Review and retry.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> LookupPurchaseOrders(string? q)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        var query = db.PurchaseOrders.AsNoTracking().Where(x => x.Status == "Open");
        var search = q?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            if (search.Length > 100) return BadRequest();
            query = query.Where(x => x.PoNumber.Contains(search) ||
                x.Supplier.EnglishName.Contains(search) || x.Supplier.ArabicName.Contains(search));
        }

        var arabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        return Json(await query.OrderByDescending(x => x.Id).Take(25).Select(x => new
        {
            Number = x.PoNumber,
            Supplier = arabic && x.Supplier.ArabicName != "" ? x.Supplier.ArabicName : x.Supplier.EnglishName,
            Date = x.PoDate
        }).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Create(string? poNo)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        if (string.IsNullOrWhiteSpace(poNo))
            return View(new ReceivingForm());

        var form = await service.LoadPurchaseOrderAsync(poNo.Trim());
        if (form is null)
        {
            ModelState.AddModelError(string.Empty, "Purchase order not found.");
            return View(new ReceivingForm { PoNumber = poNo });
        }

        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReceivingForm form, long? draftId = null)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        ViewData["DraftId"] = draftId;
        if (ModelState.IsValid)
        {
            string? error;
            try { error = await service.CreateDraftAsync(form, draftId); }
            catch (DbUpdateException) { error = "Receiving conflicted with another posting. Review and retry."; }
            if (error is null)
            {
                TempData["Success"] = "Receiving draft saved. Stock has not changed.";
                return draftId.HasValue ? RedirectToAction(nameof(Details), new { id = draftId.Value }) : RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error);
        }

        var latest = await service.LoadPurchaseOrderAsync(form.PoNumber);
        if (latest is not null)
        {
            form.SupplierName = latest.SupplierName;
            form.Status = latest.Status;
            foreach (var line in form.Lines)
            {
                var source = latest.Lines.FirstOrDefault(x => x.PurchaseOrderDetailId == line.PurchaseOrderDetailId);
                if (source is null) continue;
                line.ItemCode = source.ItemCode;
                line.Ordered = source.Ordered;
                line.Received = source.Received;
                line.Remaining = source.Remaining;
            }
        }
        return View(form);
    }

    [HttpGet]
    public async Task<IActionResult> Direct()
    {
        if (!await HasMainLocationAccess()) return Forbid();
        var form = new DirectReceivingForm { Lines = [new(), new(), new(), new()] };
        await LoadSuppliers(form);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Direct(DirectReceivingForm form, long? draftId = null)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        ViewData["DraftId"] = draftId;
        var inputErrors = EntryLineCleaner.CaptureInputErrors(ModelState);
        EntryLineCleaner.RemoveEmpty(form);
        ModelState.Clear();
        TryValidateModel(form);
        foreach (var (key, message) in inputErrors) ModelState.AddModelError(key, message);

        if (ModelState.IsValid)
        {
            string? error;
            try { error = await service.CreateDirectDraftAsync(form, draftId); }
            catch (DbUpdateException) { error = "Receiving conflicted with another posting. Review and retry."; }
            if (error is null)
            {
                TempData["Success"] = "Direct receiving draft saved. Stock has not changed.";
                return draftId.HasValue ? RedirectToAction(nameof(Details), new { id = draftId.Value }) : RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError(string.Empty, error);
        }

        await LoadSuppliers(form);
        return View(form);
    }

    private async Task LoadSuppliers(DirectReceivingForm form)
    {
        form.Suppliers = await db.Suppliers.AsNoTracking()
            .Where(x => x.IsActive || x.Id == form.SupplierId)
            .OrderBy(x => x.EnglishName)
            .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString()))
            .ToListAsync();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Post(long id)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        try
        {
            var error = await service.PostAsync(id);
            if (error is not null)
                TempData["Error"] = error;
            else
                TempData["Success"] = "Receiving posted to Main Location.";
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Stock changed during receiving. Review and retry.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Receiving conflicted with another posting. Review and retry.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
    private Task<bool> HasMainLocationAccess()
    {
        if (User.IsInRole("Admin")) return Task.FromResult(true);
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return access.CanReceiveAsync(userId);
    }
}
