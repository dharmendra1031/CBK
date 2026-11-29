using System.Security.Claims;
using CBK.Data.Data;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,LocationManager,DepartmentUser")]
public class StockController(AppDbContext db, LocationAccess access) : Controller
{
    [HttpGet]
    public async Task<IActionResult> History(long itemId, long locationId, long? branchDepartmentId = null, int page = 1)
    {
        if (!await access.CanAccessScopeAsync(User, locationId, branchDepartmentId)) return NotFound();
        var item = await db.Items.AsNoTracking().Include(x => x.Unit).SingleOrDefaultAsync(x => x.Id == itemId);
        var location = await db.Locations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == locationId);
        if (item is null || location is null) return NotFound();
        var department = branchDepartmentId.HasValue
            ? await db.BranchDepartments.AsNoTracking().Include(x => x.Department)
                .SingleOrDefaultAsync(x => x.Id == branchDepartmentId && x.LocationId == locationId)
            : null;
        if (branchDepartmentId.HasValue && department is null) return NotFound();

        const int pageSize = 50;
        var query = db.StockTransactions.AsNoTracking().Where(x => x.ItemId == itemId &&
            x.LocationId == locationId && x.BranchDepartmentId == branchDepartmentId);
        var total = await query.CountAsync();
        var pages = Math.Max(1, (total + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, pages);
        var rows = await query.OrderByDescending(x => x.PostedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        long[] Ids(string type) => rows.Where(x => x.MovementType == type).Select(x => x.SourceId).Distinct().ToArray();
        var openingIds = Ids("OPENING");
        var receivingIds = Ids("RECEIVING");
        var transferIds = Ids("TRANSFER_IN").Concat(Ids("TRANSFER_OUT")).Distinct().ToArray();
        var adjustmentIds = Ids("ADJUSTMENT");
        var opening = openingIds.Length == 0 ? new Dictionary<long, long>() :
            await db.OpeningStockDetails.AsNoTracking().Where(x => openingIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.OpeningStockId);
        var receiving = receivingIds.Length == 0 ? new Dictionary<long, long>() :
            await db.ReceivingDetails.AsNoTracking().Where(x => receivingIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.ReceivingId);
        var transfers = transferIds.Length == 0 ? new Dictionary<long, long>() :
            await db.StockTransferDetails.AsNoTracking().Where(x => transferIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.StockTransferId);
        var adjustments = adjustmentIds.Length == 0 ? new Dictionary<long, long>() :
            await db.StockAdjustmentDetails.AsNoTracking().Where(x => adjustmentIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.StockAdjustmentId);
        var balance = await db.Stocks.AsNoTracking().Where(x => x.ItemId == itemId &&
            x.LocationId == locationId && x.BranchDepartmentId == branchDepartmentId)
            .Select(x => (decimal?)x.Quantity).SingleOrDefaultAsync();
        return View(new StockHistory
        {
            ItemId = itemId, LocationId = locationId, BranchDepartmentId = branchDepartmentId,
            ItemCode = item.Code, ItemName = item.EnglishName, UnitCode = item.Unit.Code,
            LocationName = location.EnglishName, DepartmentName = department?.Department.EnglishName,
            IsMain = location.IsMain, Balance = balance ?? 0m,
            Rows = rows.Select(x =>
            {
                var (controller, references) = x.MovementType switch
                {
                    "OPENING" => ("OpeningStock", opening),
                    "RECEIVING" => ("Receivings", receiving),
                    "TRANSFER_IN" or "TRANSFER_OUT" => ("Transfers", transfers),
                    "ADJUSTMENT" => ("StockAdjustments", adjustments),
                    _ => (string.Empty, new Dictionary<long, long>())
                };
                return new StockHistoryRow(x.Id, x.PostedAt, x.MovementType, x.Quantity,
                    x.SourceId, references.TryGetValue(x.SourceId, out var voucherId) ? voucherId : null, controller);
            }).ToList(),
            Page = page, TotalPages = pages
        });
    }

    [HttpGet]
    public async Task<IActionResult> Index(long? locationId, string? q, int page = 1, long? branchDepartmentId = null, string? scope = null, string? balance = null)
    {
        const int pageSize = 50;
        var search = q?.Trim();
        scope = scope is "central" or "department" or "branch" ? scope : null;
        balance = balance is "all" or "zero" ? balance : "available";
        var query = db.Stocks.AsNoTracking();
        if (balance == "available") query = query.Where(x => x.Quantity > 0);
        else if (balance == "zero") query = query.Where(x => x.Quantity == 0);
        if (scope == "central") query = query.Where(x => x.Location.IsMain && x.BranchDepartmentId == null);
        else if (scope == "department") query = query.Where(x => x.BranchDepartmentId != null);
        else if (scope == "branch") query = query.Where(x => !x.Location.IsMain && x.BranchDepartmentId == null);

        long[]? assignedIds = null;
        long[]? departments = null;
        if (!User.IsInRole("Admin"))
        {
            var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            if (User.IsInRole("DepartmentUser"))
            {
                departments = await access.AssignedDepartmentIdsAsync(userId);
                assignedIds = await access.BranchIdsForDepartmentsAsync(departments);
                query = query.Where(x => x.BranchDepartmentId.HasValue && departments.Contains(x.BranchDepartmentId.Value));
            }
            else assignedIds = await access.AssignedIdsAsync(userId);
            query = query.Where(x => assignedIds.Contains(x.LocationId));
        }

        if (locationId > 0)
            query = query.Where(x => x.LocationId == locationId);

        if (branchDepartmentId > 0)
            query = query.Where(x => x.BranchDepartmentId == branchDepartmentId);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Item.Code.Contains(search) ||
                x.Item.EnglishName.Contains(search) ||
                (x.Item.ArabicName != null && x.Item.ArabicName.Contains(search)));

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (totalCount + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, totalPages);

        var locations = db.Locations.AsNoTracking().Where(x => x.IsActive);
        if (assignedIds is not null)
            locations = locations.Where(x => assignedIds.Contains(x.Id));

        return View(new StockList
        {
            Items = await query
                .OrderBy(x => x.LocationId).ThenBy(x => x.BranchDepartmentId).ThenBy(x => x.ItemId)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .Select(x => new StockRow
                {
                    LocationId = x.LocationId,
                    BranchDepartmentId = x.BranchDepartmentId,
                    ItemId = x.ItemId,
                    ItemCode = x.Item.Code,
                    ItemName = x.Item.EnglishName,
                    CategoryName = x.Item.Category.EnglishName,
                    LocationName = x.Location.EnglishName,
                    DepartmentName = x.BranchDepartment == null ? null : x.BranchDepartment.Department.EnglishName,
                    IsMain = x.Location.IsMain,
                    UnitCode = x.Item.Unit.Code,
                    Quantity = x.Quantity
                }).ToListAsync(),
            Locations = await locations.OrderBy(x => x.EnglishName)
                .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString()))
                .ToListAsync(),
            DepartmentOptions = await db.BranchDepartments.AsNoTracking()
                .Where(x => (assignedIds == null || assignedIds.Contains(x.LocationId)) && (departments == null || departments.Contains(x.Id)))
                .OrderBy(x => x.Location.EnglishName).ThenBy(x => x.Department.EnglishName)
                .Select(x => new StockDepartmentOption(x.Id, x.LocationId, x.Location.EnglishName + " / " + x.Department.EnglishName)).ToListAsync(),
            Scope = scope,
            Balance = balance,
            BranchDepartmentId = branchDepartmentId,
            LocationId = locationId,
            Search = search,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }
}
