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
public class PurchaseOrdersController(AppDbContext db, PurchaseOrderService orders, LocationAccess access,
    PurchaseOrderPrintService printer, PurchaseOrderDocuments documents,
    ILogger<PurchaseOrdersController> logger) : Controller
{
    [HttpGet, Authorize(Roles = "Admin")]
    public async Task<IActionResult> DownloadDocument(long id)
    {
        var document = await db.PurchaseOrders.AsNoTracking()
            .Where(x => x.Id == id && x.DocumentKey != null)
            .Select(x => new { x.DocumentKey, x.DocumentName })
            .SingleOrDefaultAsync();
        if (document is null) return NotFound();

        try
        {
            return File(documents.OpenRead(document.DocumentKey!), "application/pdf", document.DocumentName);
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }
        catch (DirectoryNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet]
    public async Task<IActionResult> Print(long id)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        var pdf = await printer.RenderPdfAsync(id);
        if (pdf is null) return NotFound();
        Response.Headers.ContentDisposition = $"inline; filename=\"purchase-order-{id}.pdf\"";
        return File(pdf, "application/pdf");
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? q, int page = 1, string? status = null)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        const int pageSize = 25;
        var search = q?.Trim();
        var query = db.PurchaseOrders.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.PoNumber.Contains(search) || x.Supplier.EnglishName.Contains(search));

        status = status is "Open" or "Closed" ? status : null;
        ViewData["Status"] = status;
        if (status is not null) query = query.Where(x => x.Status == status);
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
                    Status = x.Status,
                    HasDocument = x.DocumentKey != null
                }).ToListAsync(),
            Search = search,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(long id)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        var po = await db.PurchaseOrders.AsNoTracking().Include(x => x.Supplier)
            .Include(x => x.Lines).ThenInclude(x => x.Item).ThenInclude(x => x.Unit)
            .SingleOrDefaultAsync(x => x.Id == id);
        if (po is null) return NotFound();
        var lineIds = po.Lines.Select(x => x.Id).ToArray();
        var posted = await db.ReceivingDetails.AsNoTracking()
            .Where(x => x.Receiving.IsPosted && x.PurchaseOrderDetailId.HasValue &&
                lineIds.Contains(x.PurchaseOrderDetailId.Value))
            .GroupBy(x => x.PurchaseOrderDetailId)
            .Select(g => new { Id = g.Key!.Value, Quantity = g.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.Id, x => x.Quantity);
        ViewData["Received"] = posted;
        return View(po);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (!await HasMainLocationAccess()) return Forbid();
        var form = new PurchaseOrderForm { Lines = [new(), new(), new(), new()] };
        await LoadSuppliers(form);
        return View(form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PurchaseOrderForm form, IFormFile? document,
        CancellationToken cancellationToken)
    {
        if (!await HasMainLocationAccess()) return Forbid();
        if (document is not null && !User.IsInRole("Admin")) return Forbid();
        var inputErrors = EntryLineCleaner.CaptureInputErrors(ModelState);
        EntryLineCleaner.RemoveEmpty(form);
        ModelState.Clear();
        TryValidateModel(form);
        foreach (var (key, message) in inputErrors) ModelState.AddModelError(key, message);
        if (form.Lines.Count == 0)
            ModelState.AddModelError(nameof(form.Lines), "Add at least one item.");

        var documentName = document is null ? null : Path.GetFileName(document.FileName.Replace('\\', '/'));
        string? documentKey = null;
        if (ModelState.IsValid && document is not null)
        {
            try
            {
                if (documentName!.Length > 255 || !await PurchaseOrderDocuments.IsPdfAsync(document, cancellationToken))
                    ModelState.AddModelError(nameof(document), "Select a PDF up to 10 MB with a filename of at most 255 characters.");
                else
                    documentKey = await documents.SaveAsync(document, cancellationToken);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                logger.LogError(exception, "Could not save a purchase order document.");
                ModelState.AddModelError(nameof(document), "The document could not be saved. Select it again and retry.");
            }
        }

        if (ModelState.IsValid)
        {
            try
            {
                var (_, error) = await orders.CreateAsync(form, documentKey, documentName);
                if (error is null)
                {
                    documentKey = null;
                    TempData["Success"] = "Purchase order created.";
                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(string.Empty, error);
            }
            catch (DbUpdateException)
            {
                if (await db.PurchaseOrders.AnyAsync(x => x.PoNumber == form.PoNo.Trim()))
                    ModelState.AddModelError(nameof(form.PoNo), "This PO number already exists.");
                else
                    throw;
            }
            finally
            {
                if (documentKey is not null) documents.Delete(documentKey);
            }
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
    private Task<bool> HasMainLocationAccess()
    {
        if (User.IsInRole("Admin")) return Task.FromResult(true);
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return access.CanReceiveAsync(userId);
    }
}
