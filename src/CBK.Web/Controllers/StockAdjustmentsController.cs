using System.Security.Claims;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,LocationManager,DepartmentUser")]
public sealed class StockAdjustmentsController(
    AppDbContext db, StockAdjustmentService service, LocationAccess access,
    StockAdjustmentPrintService printer) : Controller
{
    private long UserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null)
    {
        var query = db.StockAdjustments.AsNoTracking().AsQueryable();
        if (!User.IsInRole("Admin") && User.IsInRole("DepartmentUser"))
        {
            var departments = await access.AssignedDepartmentIdsAsync(UserId);
            query = query.Where(x => x.BranchDepartmentId.HasValue && departments.Contains(x.BranchDepartmentId.Value));
        }
        else if (!User.IsInRole("Admin"))
        {
            var assigned = await access.AssignedIdsAsync(UserId);
            query = query.Where(x => assigned.Contains(x.LocationId));
        }

        const int size = 25;
        status = status is "Pending Approval" or "Approved" or "Rejected" or "Posted" ? status : null;
        ViewData["Status"] = status;
        if (status is not null) query = query.Where(x => x.Status == status);
        var count = await query.CountAsync();
        var pages = Math.Max(1, (count + size - 1) / size);
        page = Math.Clamp(page, 1, pages);
        return View(new PagedList<StockAdjustmentRow>
        {
            Items = await query.OrderByDescending(x => x.Id)
                .Skip((page - 1) * size).Take(size)
                .Select(x => new StockAdjustmentRow
                {
                    Id = x.Id,
                    RequestedAt = x.RequestedAt,
                    LocationName = x.BranchDepartment == null ? x.Location.EnglishName : x.Location.EnglishName + " / " + x.BranchDepartment.Department.EnglishName,
                    Reason = x.Reason,
                    Status = x.Status
                }).ToListAsync(),
            Page = page,
            TotalPages = pages,
            TotalCount = count
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new StockAdjustmentForm { Lines = [new(), new()] };
        await LoadLocations(form);
        return View(form);
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> AvailableStock(long locationId, string? code, long? branchDepartmentId = null)
    {
        if (locationId <= 0 || string.IsNullOrWhiteSpace(code) || code.Length > 40)
            return BadRequest();
        if (!await access.CanAccessScopeAsync(User, locationId, branchDepartmentId))
            return Forbid();

        if (!await service.ValidScopeAsync(locationId, branchDepartmentId)) return BadRequest();
        var itemCode = code.Trim().ToUpperInvariant();
        var stock = await db.Items.AsNoTracking()
            .Where(x => x.IsActive && x.Code == itemCode &&
                db.Locations.Any(l => l.Id == locationId && l.IsActive))
            .Select(x => new
            {
                Quantity = db.Stocks.Where(s => s.LocationId == locationId && s.BranchDepartmentId == branchDepartmentId && s.ItemId == x.Id)
                    .Select(s => (decimal?)s.Quantity).FirstOrDefault() ?? 0m
            }).FirstOrDefaultAsync();

        return stock is null ? NotFound() : Json(stock);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StockAdjustmentForm form)
    {
        if (form.LocationId > 0 && !await access.CanAccessScopeAsync(User, form.LocationId, form.BranchDepartmentId))
            return Forbid();

        var inputErrors = EntryLineCleaner.CaptureInputErrors(ModelState);
        form.Lines.RemoveAll(x => string.IsNullOrWhiteSpace(x.ItemCode) &&
            x.Quantity is null && x.SystemQuantity is null);
        ModelState.Clear();
        TryValidateModel(form);
        foreach (var (key, message) in inputErrors)
            ModelState.AddModelError(key, message);

        if (ModelState.IsValid)
        {
            var (id, error) = await service.CreateAsync(form, UserId);
            if (error is null)
            {
                TempData["Success"] = "Adjustment submitted for approval. Stock has not changed.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.AddModelError(string.Empty, error);
        }

        await LoadLocations(form);
        return View(form);
    }

    [HttpGet]
    public async Task<IActionResult> Details(long id)
    {
        var adjustment = await db.StockAdjustments.AsNoTracking()
            .Include(x => x.Location)
            .Include(x => x.BranchDepartment).ThenInclude(x => x!.Department)
            .Include(x => x.Lines).ThenInclude(x => x.Item)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (adjustment is null)
            return NotFound();
        if (!await access.CanAccessScopeAsync(User, adjustment.LocationId, adjustment.BranchDepartmentId))
            return NotFound();

        return View(adjustment);
    }

    [HttpGet]
    public async Task<IActionResult> Print(long id)
    {
        var scope = await db.StockAdjustments.AsNoTracking()
            .Where(x => x.Id == id).Select(x => new { x.LocationId, x.BranchDepartmentId }).SingleOrDefaultAsync();
        if (scope is null || !await access.CanAccessScopeAsync(User, scope.LocationId, scope.BranchDepartmentId))
            return NotFound();

        var pdf = await printer.RenderPdfAsync(id);
        if (pdf is null) return NotFound();
        Response.Headers.ContentDisposition = $"inline; filename=\"stock-adjustment-{id}.pdf\"";
        return File(pdf, "application/pdf");
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(long id, bool approve, string? remarks)
    {
        try
        {
            var error = await service.ReviewAsync(id, approve, UserId, remarks);
            TempData[error is null ? "Success" : "Error"] =
                error ?? (approve ? "Adjustment approved. Stock has not changed." : "Adjustment rejected.");
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Approval conflicted with another request. Refresh and retry.";
        }
        catch (SqlException error) when (error.Number is 1205 or 1222)
        {
            TempData["Error"] = "Another stock operation is in progress. Refresh and retry.";
        }
        catch (InvalidOperationException error)
            when (error.InnerException?.InnerException is SqlException { Number: 1205 or 1222 })
        {
            TempData["Error"] = "Another stock operation is in progress. Refresh and retry.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, Authorize(Roles = "Admin"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Post(long id)
    {
        try
        {
            var error = await service.PostAsync(id, UserId);
            TempData[error is null ? "Success" : "Error"] = error ?? "Stock adjustment posted.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Stock was updated by another transaction. Refresh and retry.";
        }
        catch (InvalidOperationException error)
            when (error.InnerException?.InnerException is SqlException { Number: 1205 or 1222 })
        {
            TempData["Error"] = "Another stock operation is in progress. Refresh and retry.";
        }
        catch (InvalidOperationException)
        {
            TempData["Error"] = "Unable to post stock adjustment. Check available stock.";
        }
        catch (SqlException error) when (error.Number is 1205 or 1222)
        {
            TempData["Error"] = "Another stock operation is in progress. Refresh and retry.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task LoadLocations(StockAdjustmentForm form)
    {
        var locations = db.Locations.AsNoTracking().Where(x => x.IsActive);
        long[]? departments = null;
        if (!User.IsInRole("Admin"))
        {
            long[] assigned;
            if (User.IsInRole("DepartmentUser"))
            {
                departments = await access.AssignedDepartmentIdsAsync(UserId);
                assigned = await access.BranchIdsForDepartmentsAsync(departments);
            }
            else assigned = await access.AssignedIdsAsync(UserId);
            locations = locations.Where(x => assigned.Contains(x.Id));
        }

        var arabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        form.Departments = await db.BranchDepartments.AsNoTracking()
            .Where(x => x.IsActive && x.Department.IsActive && locations.Any(l => l.Id == x.LocationId) && (departments == null || departments.Contains(x.Id)))
            .OrderBy(x => x.Department.EnglishName)
            .Select(x => new TransferDepartmentOption(x.Id, x.LocationId,
                arabic && x.Department.ArabicName.Trim() != "" ? x.Department.ArabicName : x.Department.EnglishName)).ToListAsync();
        form.Locations = await locations.OrderBy(x => x.EnglishName)
            .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString()))
            .ToListAsync();
    }
}
