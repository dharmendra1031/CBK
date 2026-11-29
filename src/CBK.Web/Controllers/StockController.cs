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
    public async Task<IActionResult> Index(long? locationId, string? q, int page = 1, long? branchDepartmentId = null)
    {
        const int pageSize = 50;
        var search = q?.Trim();
        var query = db.Stocks.AsNoTracking().Where(x => x.Quantity > 0);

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
                    ItemId = x.ItemId,
                    ItemCode = x.Item.Code,
                    ItemName = x.Item.EnglishName,
                    CategoryName = x.Item.Category.EnglishName,
                    LocationName = x.BranchDepartment == null ? x.Location.EnglishName :
                        x.Location.EnglishName + " / " + x.BranchDepartment.Department.EnglishName,
                    UnitCode = x.Item.Unit.Code,
                    Quantity = x.Quantity
                }).ToListAsync(),
            Locations = await locations.OrderBy(x => x.EnglishName)
                .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString()))
                .ToListAsync(),
            Departments = await db.BranchDepartments.AsNoTracking()
                .Where(x => (assignedIds == null || assignedIds.Contains(x.LocationId)) && (departments == null || departments.Contains(x.Id)))
                .OrderBy(x => x.Location.EnglishName).ThenBy(x => x.Department.EnglishName)
                .Select(x => new SelectListItem(x.Location.EnglishName + " / " + x.Department.EnglishName, x.Id.ToString())).ToListAsync(),
            BranchDepartmentId = branchDepartmentId,
            LocationId = locationId,
            Search = search,
            Page = page,
            TotalPages = totalPages,
            TotalCount = totalCount
        });
    }
}
