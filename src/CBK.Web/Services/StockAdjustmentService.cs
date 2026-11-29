using System.Data;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public sealed class StockAdjustmentService(AppDbContext db, StockMovementService movements)
{
    public async Task<(long Id, string? Error)> CreateAsync(StockAdjustmentForm form, long userId)
    {
        if (string.IsNullOrWhiteSpace(form.Reason) || form.Reason.Length > 80 ||
            form.Remarks?.Length > 500)
            return (0, "Select a valid reason and keep remarks within 500 characters.");

        if (!await ValidScopeAsync(form.LocationId, form.BranchDepartmentId))
            return (0, "Select an active location.");

        if (form.Lines.Count == 0 || form.Lines.Any(x =>
            string.IsNullOrWhiteSpace(x.ItemCode) || x.Quantity is null or < 0 or > 999999999999999.999m ||
            x.SystemQuantity is null or < 0 or > 999999999999999.999m ||
            (x.Quantity.HasValue && decimal.Round(x.Quantity.Value, 3) != x.Quantity.Value)))
            return (0, "Enter valid items and physical quantities (up to 3 decimal places).");

        var codes = form.Lines.Select(x => x.ItemCode.Trim().ToUpperInvariant()).ToArray();
        if (codes.Distinct(StringComparer.Ordinal).Count() != codes.Length)
            return (0, "Each item can be counted only once per voucher.");

        var items = await db.Items.AsNoTracking()
            .Where(x => x.IsActive && codes.Contains(x.Code))
            .Select(x => new { x.Id, x.Code })
            .ToDictionaryAsync(x => x.Code, x => x.Id);
        if (items.Count != codes.Length)
            return (0, "One or more items are missing or inactive.");

        var ids = items.Values.ToArray();
        var stock = await db.Stocks.AsNoTracking()
            .Where(x => x.LocationId == form.LocationId && x.BranchDepartmentId == form.BranchDepartmentId && ids.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity })
            .ToDictionaryAsync(x => x.ItemId, x => x.Quantity);

        for (var index = 0; index < codes.Length; index++)
        {
            if (form.Lines[index].SystemQuantity != stock.GetValueOrDefault(items[codes[index]]))
                return (0, "System stock changed. Reload the item stock before submitting.");
        }

        var lines = form.Lines.Select((line, index) => new StockAdjustmentDetail
        {
            ItemId = items[codes[index]],
            SystemQuantity = stock.GetValueOrDefault(items[codes[index]]),
            CountedQuantity = line.Quantity!.Value
        }).ToList();

        if (lines.All(x => x.SystemQuantity == x.CountedQuantity))
            return (0, "No stock difference found.");

        var adjustment = new StockAdjustment
        {
            LocationId = form.LocationId,
            BranchDepartmentId = form.BranchDepartmentId,
            RequestedById = userId,
            RequestedAt = DateTime.UtcNow,
            Reason = form.Reason.Trim(),
            Remarks = form.Remarks?.Trim(),
            Lines = lines
        };

        db.StockAdjustments.Add(adjustment);
        await db.SaveChangesAsync();
        return (adjustment.Id, null);
    }

    public async Task<string?> ReviewAsync(long id, bool approve, long adminId, string? remarks)
    {
        if (remarks?.Length > 500)
            return "Review remarks cannot exceed 500 characters.";

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var adjustment = await db.StockAdjustments.FirstOrDefaultAsync(x => x.Id == id);
        if (adjustment is null)
            return "Voucher not found.";
        if (adjustment.Status != "Pending Approval")
            return "This voucher has already been reviewed.";

        if (approve && !await ValidScopeAsync(adjustment.LocationId, adjustment.BranchDepartmentId))
            return "Select an active location and department.";

        adjustment.Status = approve ? "Approved" : "Rejected";
        adjustment.ReviewedById = adminId;
        adjustment.ReviewedAt = DateTime.UtcNow;
        adjustment.ReviewRemarks = remarks?.Trim();

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }

    public async Task<string?> PostAsync(long id, long adminId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var adjustment = await db.StockAdjustments.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (adjustment is null)
            return "Voucher not found.";
        if (adjustment.Status == "Posted")
            return null;
        if (adjustment.Status != "Approved")
            return "Approve this voucher before posting.";
        if (!await ValidScopeAsync(adjustment.LocationId, adjustment.BranchDepartmentId))
            return "Location is no longer active.";
        if (adjustment.Lines.Count == 0 ||
            adjustment.Lines.Any(x => x.SystemQuantity < 0 || x.CountedQuantity < 0) ||
            adjustment.Lines.Select(x => x.ItemId).Distinct().Count() != adjustment.Lines.Count)
            return "Invalid adjustment lines.";

        var itemIds = adjustment.Lines.Select(x => x.ItemId).ToArray();
        if (await db.Items.CountAsync(x => x.IsActive && itemIds.Contains(x.Id)) != itemIds.Length)
            return "One or more items are missing or inactive.";

        var current = await db.Stocks.AsNoTracking()
            .Where(x => x.LocationId == adjustment.LocationId && x.BranchDepartmentId == adjustment.BranchDepartmentId && itemIds.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity })
            .ToDictionaryAsync(x => x.ItemId, x => x.Quantity);

        if (adjustment.Lines.Any(x => current.GetValueOrDefault(x.ItemId) != x.SystemQuantity))
            return "Stock changed after this voucher was created. Create a new voucher with the current quantities.";

        var changes = adjustment.Lines
            .Where(x => x.CountedQuantity != x.SystemQuantity)
            .Select(x => new StockChange(x.ItemId, x.CountedQuantity - x.SystemQuantity, "ADJUSTMENT", x.Id))
            .ToArray();

        if (changes.Length == 0)
            return "No stock difference found.";

        var lineIds = changes.Select(x => x.SourceId).ToArray();
        if (await db.StockTransactions.AnyAsync(x => x.MovementType == "ADJUSTMENT" &&
            x.LocationId == adjustment.LocationId && lineIds.Contains(x.SourceId)))
            return "This adjustment already exists in stock history. Contact an administrator.";

        await movements.ApplyAsync(adjustment.LocationId, changes, adjustment.BranchDepartmentId);
        adjustment.Status = "Posted";
        adjustment.PostedById = adminId;
        adjustment.PostedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }
    public Task<bool> ValidScopeAsync(long locationId, long? branchDepartmentId) =>
        branchDepartmentId.HasValue
            ? db.BranchDepartments.AnyAsync(x => x.Id == branchDepartmentId && x.LocationId == locationId &&
                x.IsActive && x.Department.IsActive && x.Location.IsActive)
            : db.Locations.AnyAsync(x => x.Id == locationId && x.IsActive);
}
