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

[Authorize(Roles = "Admin,LocationManager,DepartmentUser")]
public class TransfersController(AppDbContext db, StockTransferService service, LocationAccess access) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1, string? status = null, string? q = null, long? locationId = null, long? branchDepartmentId = null)
    {
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var query = db.StockTransfers.AsNoTracking();
        if (!User.IsInRole("Admin") && User.IsInRole("DepartmentUser"))
        {
            var departments = await access.AssignedDepartmentIdsAsync(userId);
            query = query.Where(x => x.RequestedById == userId && x.BranchDepartmentId.HasValue && departments.Contains(x.BranchDepartmentId.Value));
        }
        else if (!User.IsInRole("Admin"))
        {
            var assigned = await access.AssignedIdsAsync(userId);
            query = query.Where(x => x.RequestedById == userId && assigned.Contains(x.ToLocationId));
        }

        var search = q?.Trim();
        ViewData["LocationId"] = locationId;
        ViewData["BranchDepartmentId"] = branchDepartmentId;
        ViewData["Locations"] = await query.Select(x => new { x.ToLocationId, x.ToLocation.EnglishName })
            .Distinct().OrderBy(x => x.EnglishName)
            .Select(x => new SelectListItem(x.EnglishName, x.ToLocationId.ToString())).ToListAsync();
        var departmentOptions = query.Where(x => x.BranchDepartmentId.HasValue);
        if (locationId.HasValue) departmentOptions = departmentOptions.Where(x => x.ToLocationId == locationId.Value);
        ViewData["Departments"] = await departmentOptions
            .Select(x => new { Id = x.BranchDepartmentId!.Value, Location = x.ToLocation.EnglishName, Department = x.BranchDepartment!.Department.EnglishName })
            .Distinct().OrderBy(x => x.Location).ThenBy(x => x.Department)
            .Select(x => new SelectListItem(x.Location + " / " + x.Department, x.Id.ToString())).ToListAsync();
        if (locationId.HasValue) query = query.Where(x => x.ToLocationId == locationId.Value);
        if (branchDepartmentId.HasValue) query = query.Where(x => x.BranchDepartmentId == branchDepartmentId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            if (long.TryParse(search, out var id)) query = query.Where(x => x.Id == id);
            else query = query.Where(x => x.ToLocation.EnglishName.Contains(search) ||
                x.ToLocation.ArabicName.Contains(search) ||
                (x.BranchDepartment != null && (x.BranchDepartment.Department.EnglishName.Contains(search) ||
                    x.BranchDepartment.Department.ArabicName.Contains(search))));
        }

        const int pageSize = 25;
        status = status is "Pending Approval" or "Approved" or "Rejected" or "Transferred" ? status : null;
        ViewData["Status"] = status;
        if (status is not null) query = query.Where(x => x.Status == status);
        var count = await query.CountAsync();
        var pages = Math.Max(1, (count + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, pages);

        return View(new PagedList<TransferRow>
        {
            Items = await query.OrderByDescending(x => x.Id)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new TransferRow
                {
                    Id = x.Id,
                    RequestedAt = x.RequestedAt,
                    FromLocationName = x.FromLocation.EnglishName,
                    ToLocationName = x.ToLocation.EnglishName,
                    DepartmentName = x.BranchDepartment == null ? null : x.BranchDepartment.Department.EnglishName,
                    Status = x.Status
                }).ToListAsync(),
            Search = search,
            Page = page,
            TotalPages = pages,
            TotalCount = count
        });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new StockTransferForm { Lines = [new(), new(), new(), new()] };
        await LoadOptions(form);
        return View(form);
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> AvailableStock(string? code)
    {
        if (!User.IsInRole("Admin") && User.IsInRole("DepartmentUser") &&
            (await access.AssignedDepartmentIdsAsync(long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!))).Length == 0)
            return Forbid();
        var itemCode = code?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(itemCode) || itemCode.Length > 40)
            return BadRequest();

        var item = await db.Items.AsNoTracking()
            .Where(x => x.Code == itemCode && x.IsActive)
            .Select(x => new
            {
                Available = db.Stocks
                    .Where(stock => stock.ItemId == x.Id &&
                        stock.BranchDepartmentId == null && stock.Location.IsMain && stock.Location.IsActive)
                    .Select(stock => (decimal?)stock.Quantity)
                    .FirstOrDefault() ?? 0m
            })
            .FirstOrDefaultAsync();

        return item is null ? NotFound() : Json(new { available = item.Available });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StockTransferForm form)
    {
        var inputErrors = EntryLineCleaner.CaptureInputErrors(ModelState);
        EntryLineCleaner.RemoveEmpty(form);
        ModelState.Clear();
        TryValidateModel(form);
        foreach (var (key, message) in inputErrors) ModelState.AddModelError(key, message);
        if (form.Lines.Count == 0)
            ModelState.AddModelError(nameof(form.Lines), "Add at least one item.");

        if (ModelState.IsValid)
        {
            var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (!await access.CanAccessScopeAsync(User, form.ToLocationId, form.BranchDepartmentId))
                return Forbid();

            var (_, error) = await service.RequestAsync(form, userId);
            if (error is null)
            {
                TempData["Success"] = "Transfer request sent for approval. Stock has not changed.";
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, error);
        }

        await LoadOptions(form);
        return View(form);
    }

    [HttpGet]
    public async Task<IActionResult> Details(long id)
    {
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var transfer = await db.StockTransfers.AsNoTracking()
            .Include(x => x.FromLocation).Include(x => x.ToLocation)
            .Include(x => x.BranchDepartment).ThenInclude(x => x!.Department)
            .Include(x => x.Lines).ThenInclude(x => x.Item)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (transfer is null ||
            (!User.IsInRole("Admin") && (transfer.RequestedById != userId ||
                !await access.CanAccessScopeAsync(User, transfer.ToLocationId, transfer.BranchDepartmentId))))
            return NotFound();

        return View(transfer);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Execute(long id)
    {
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!User.IsInRole("Admin"))
        {
            var transfer = await db.StockTransfers.AsNoTracking()
                .Where(x => x.Id == id)
                .Select(x => new { x.ToLocationId, x.RequestedById, x.BranchDepartmentId })
                .FirstOrDefaultAsync();
            if (transfer is null || transfer.RequestedById != userId ||
                !await access.CanAccessScopeAsync(User, transfer.ToLocationId, transfer.BranchDepartmentId))
                return Forbid();
        }

        try
        {
            var error = await service.ExecuteAsync(id, userId, User.IsInRole("Admin"), User.IsInRole("DepartmentUser"));
            if (error is not null)
                TempData["Error"] = error;
            else
                TempData["Success"] = "Transfer completed. Stock updated at both locations.";
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Stock was updated by another user. Please review and retry.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "Stock posting conflicted with another transaction. Please retry.";
        }
        catch (InvalidOperationException error)
            when (error.InnerException?.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 1205 or 1222 })
        {
            TempData["Error"] = "Another transfer is updating stock. Refresh and try again.";
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task LoadOptions(StockTransferForm form)
    {
        long[]? assignedIds = null;
        long[]? departments = null;
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (!User.IsInRole("Admin"))
        {
            if (User.IsInRole("DepartmentUser"))
            {
                departments = await access.AssignedDepartmentIdsAsync(userId);
                assignedIds = await access.BranchIdsForDepartmentsAsync(departments);
            }
            else assignedIds = await access.AssignedIdsAsync(userId);
        }

        var locations = db.Locations.AsNoTracking().Where(x => x.IsActive && !x.IsMain);
        if (assignedIds is not null)
            locations = locations.Where(x => assignedIds.Contains(x.Id));

        var arabic = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        form.Departments = await db.BranchDepartments.AsNoTracking()
            .Where(x => x.IsActive && x.Department.IsActive && locations.Any(l => l.Id == x.LocationId) && (departments == null || departments.Contains(x.Id)))
            .OrderBy(x => x.Department.EnglishName)
            .Select(x => new TransferDepartmentOption(x.Id, x.LocationId,
                arabic && x.Department.ArabicName.Trim() != "" ? x.Department.ArabicName : x.Department.EnglishName)).ToListAsync();
        var locationIds = form.Departments.Select(x => x.LocationId).Distinct().ToArray();
        form.Locations = await locations.Where(x => locationIds.Contains(x.Id)).OrderBy(x => x.EnglishName)
            .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString()))
            .ToListAsync();


    }
}
