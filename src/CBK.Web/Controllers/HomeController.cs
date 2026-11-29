using System.Security.Claims;
using CBK.Data.Data;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,LocationManager,DepartmentUser")]
public class HomeController(AppDbContext db, LocationAccess access) : Controller
{
    public async Task<IActionResult> Index()
    {
        var isAdmin = User.IsInRole("Admin");
        var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var departmentUser = !isAdmin && User.IsInRole("DepartmentUser");
        var departments = departmentUser ? await access.AssignedDepartmentIdsAsync(userId) : Array.Empty<long>();
        var assigned = isAdmin ? Array.Empty<long>() : departmentUser
            ? await access.BranchIdsForDepartmentsAsync(departments) : await access.AssignedIdsAsync(userId);
        var mainId = await db.Locations.AsNoTracking().Where(x => x.IsMain && x.IsActive)
            .Select(x => x.Id).SingleOrDefaultAsync();
        var canUseMain = mainId != 0 && (isAdmin || (!departmentUser && assigned.Contains(mainId)));
        var locations = db.Locations.AsNoTracking();
        if (!isAdmin) locations = locations.Where(x => assigned.Contains(x.Id));
        var transfers = db.StockTransfers.AsNoTracking();
        if (!isAdmin) transfers = transfers.Where(x => x.RequestedById == userId && assigned.Contains(x.ToLocationId));

        if (departmentUser) transfers = transfers.Where(x => x.BranchDepartmentId.HasValue && departments.Contains(x.BranchDepartmentId.Value));

        // Posting timestamps are UTC; the dashboard's calendar day follows Kuwait (UTC+3).
        var todayStart = DateTime.UtcNow.AddHours(3).Date.AddHours(-3);
        var tomorrowStart = todayStart.AddDays(1);
        var visibleStock = db.Stocks.AsNoTracking().AsQueryable();
        if (!isAdmin) visibleStock = visibleStock.Where(x => assigned.Contains(x.LocationId));

        if (departmentUser) visibleStock = visibleStock.Where(x => x.BranchDepartmentId.HasValue && departments.Contains(x.BranchDepartmentId.Value));

        var lowStockItems = isAdmin
            ? await db.Items.CountAsync(x => x.IsActive &&
                !visibleStock.Any(s => s.ItemId == x.Id && s.Quantity > 0))
            : await visibleStock.Where(s => s.Item.IsActive && s.Quantity <= 0 &&
                !visibleStock.Any(other => other.ItemId == s.ItemId && other.Quantity > 0))
                .Select(s => s.ItemId).Distinct().CountAsync();

        var cards = new List<DashboardCard>
        {
            new(isAdmin ? "Total Locations" : "Assigned Locations", await locations.CountAsync())
        };

        cards.Add(new(isAdmin ? "Active branch departments" : "Assigned branch departments",
            await db.BranchDepartments.CountAsync(x => x.IsActive && x.Department.IsActive && x.Location.IsActive &&
                (isAdmin || assigned.Contains(x.LocationId)) && (!departmentUser || departments.Contains(x.Id)))));

        if (isAdmin)
        {
            cards.Add(new("Total Suppliers", await db.Suppliers.CountAsync()));
            cards.Add(new("Total Items", await db.Items.CountAsync()));
        }
        else
        {
            cards.Add(new("Stocked Items", await visibleStock.Where(s => s.Item.IsActive && s.Quantity > 0)
                .Select(s => s.ItemId).Distinct().CountAsync()));
        }

        if (canUseMain)
        {
            cards.Add(new("Main Location Stock Items",
                await db.Stocks.CountAsync(x => x.LocationId == mainId && x.BranchDepartmentId == null && x.Quantity > 0)));
            cards.Add(new("Pending Purchase Orders",
                await db.PurchaseOrders.CountAsync(x => x.Status == "Open"), Controller: "PurchaseOrders", Status: "Open"));
            cards.Add(new("Pending Receivings", await db.Receivings.CountAsync(x => !x.IsPosted), Controller: "Receivings", Status: "Draft"));
        }

        cards.Add(new("Pending Transfer Requests", await transfers.CountAsync(x => x.Status == "Pending Approval"), Controller: isAdmin ? "Approvals" : "Transfers", Status: "Pending Approval"));
        cards.Add(new("Approved Transfers", await transfers.CountAsync(x => x.Status == "Approved"), "Approved, awaiting execution", "Transfers", "Approved"));
        if (isAdmin)
        {
            cards.Add(new("Pending adjustment approvals", await db.StockAdjustments.CountAsync(x => x.Status == "Pending Approval"), Controller: "StockAdjustments", Status: "Pending Approval"));
            cards.Add(new("Adjustments awaiting posting", await db.StockAdjustments.CountAsync(x => x.Status == "Approved"), Controller: "StockAdjustments", Status: "Approved"));
        }

        if (canUseMain)
        {
            cards.Add(new("Today's Receiving",
                await db.Receivings.CountAsync(x => x.IsPosted && x.PostedAt >= todayStart && x.PostedAt < tomorrowStart),
                "Posted today, Kuwait time"));
        }

        cards.Add(new("Today's Transfers", await transfers.CountAsync(x => x.Status == "Transferred" &&
            x.ExecutedAt >= todayStart && x.ExecutedAt < tomorrowStart), "Executed today, Kuwait time"));
        cards.Add(new("Low Stock Items", lowStockItems,
            isAdmin ? "Active items with zero available stock" : "Assigned location items with zero stock"));

        return View(new DashboardSummary
        {
            Cards = cards,
            MainLocationName = canUseMain ? await db.Locations.Where(x => x.Id == mainId).Select(x => x.EnglishName).SingleOrDefaultAsync() : null,
            CanUseMainLocation = canUseMain,
            CanRequestTransfer = mainId != 0 && await locations.AnyAsync(x => x.IsActive && !x.IsMain)
        });
    }

    [AllowAnonymous]
    public IActionResult Error()
    {
        TempData["Error"] = "Something went wrong. Please try again or contact the administrator.";
        return View();
    }
}
