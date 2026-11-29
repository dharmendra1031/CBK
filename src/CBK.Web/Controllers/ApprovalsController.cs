using System.Security.Claims;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin")]
public class ApprovalsController(AppDbContext db, StockTransferService service) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var requests = await db.StockTransfers.AsNoTracking()
            .Where(x => x.Status == "Pending Approval")
            .Include(x => x.FromLocation).Include(x => x.ToLocation)
            .Include(x => x.BranchDepartment).ThenInclude(x => x!.Department)
            .OrderBy(x => x.RequestedAt)
            .Take(100).ToListAsync();

        ViewData["AdjustmentPendingCount"] = await db.StockAdjustments.CountAsync(x => x.Status == "Pending Approval");
        ViewData["TransferApprovedCount"] = await db.StockTransfers.CountAsync(x => x.Status == "Approved");
        ViewData["AdjustmentApprovedCount"] = await db.StockAdjustments.CountAsync(x => x.Status == "Approved");
        return View(requests);
    }

    [HttpGet]
    public async Task<IActionResult> Review(long id)
    {
        var request = await db.StockTransfers.AsNoTracking()
            .Include(x => x.FromLocation).Include(x => x.ToLocation)
            .Include(x => x.BranchDepartment).ThenInclude(x => x!.Department)
            .Include(x => x.Lines).ThenInclude(x => x.Item)
            .FirstOrDefaultAsync(x => x.Id == id);
        return request is null ? NotFound() : View(request);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(long id, bool approve, string? remarks)
    {
        if (remarks?.Length > 500)
            TempData["Error"] = "Admin remarks must be under 500 characters.";
        else
        {
            var userId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            try
            {
                var error = await service.ReviewAsync(id, approve, userId, remarks);
                if (error is not null) TempData["Error"] = error;
                else TempData["Success"] = approve ? "Transfer approved. Stock has not changed." : "Transfer rejected.";
            }
            catch (DbUpdateConcurrencyException)
            {
                TempData["Error"] = "This request was already updated. Refresh the page.";
            }
        }

        return RedirectToAction(nameof(Review), new { id });
    }
}
