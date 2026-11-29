using System.Data;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public sealed class StockTransferService(AppDbContext db, StockMovementService movements)
{
    public async Task<(long Id, string? Error)> RequestAsync(StockTransferForm form, long userId)
    {
        var main = await db.Locations.AsNoTracking()
            .Where(x => x.IsMain && x.IsActive).Select(x => x.Id).SingleOrDefaultAsync();
        if (main == 0)
            return (0, "Configure one active Main Location first.");

        if (!await IsValidDestinationAsync(form.ToLocationId, form.BranchDepartmentId))
            return (0, "Select an active department in the destination branch.");

        if (form.Lines.Count == 0 ||
            form.Lines.Any(x => string.IsNullOrWhiteSpace(x.ItemCode) || x.Quantity is null or <= 0))
            return (0, "Add at least one item with a valid quantity.");

        var codes = form.Lines.Select(x => x.ItemCode.Trim().ToUpperInvariant()).ToArray();
        if (codes.Distinct(StringComparer.Ordinal).Count() != codes.Length)
            return (0, "Each item can be added only once per transfer.");

        var items = await db.Items.AsNoTracking()
            .Where(x => x.IsActive && codes.Contains(x.Code))
            .Select(x => new { x.Code, x.Id })
            .ToDictionaryAsync(x => x.Code, x => x.Id);

        if (items.Count != codes.Length)
            return (0, "One or more items are missing or inactive.");

        var itemIds = items.Values.ToArray();
        var availableStock = await db.Stocks.AsNoTracking()
            .Where(x => x.LocationId == main && x.BranchDepartmentId == null && itemIds.Contains(x.ItemId))
            .Select(x => new { x.ItemId, x.Quantity })
            .ToDictionaryAsync(x => x.ItemId, x => x.Quantity);

        for (var i = 0; i < form.Lines.Count; i++)
        {
            var requested = form.Lines[i].Quantity!.Value;
            var available = availableStock.GetValueOrDefault(items[codes[i]]);
            if (requested > available)
                return (0, $"Insufficient Main Location stock for {codes[i]}. Available: {available:0.###}, requested: {requested:0.###}.");
        }

        var transfer = new StockTransfer
        {
            FromLocationId = main,
            ToLocationId = form.ToLocationId,
            BranchDepartmentId = form.BranchDepartmentId,
            RequestedById = userId,
            RequestedAt = DateTime.UtcNow,
            Remarks = form.Remarks?.Trim(),
            Lines = form.Lines.Select((line, index) => new StockTransferDetail
            {
                ItemId = items[codes[index]],
                Quantity = line.Quantity!.Value
            }).ToList()
        };

        db.StockTransfers.Add(transfer);
        await db.SaveChangesAsync();
        return (transfer.Id, null);
    }

    public async Task<string?> ReviewAsync(long id, bool approve, long adminId, string? remarks)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var transfer = await db.StockTransfers.FirstOrDefaultAsync(x => x.Id == id);
        if (transfer is null) return "Transfer request not found.";
        if (transfer.Status != "Pending Approval") return "This request has already been reviewed.";
        if (approve && !await IsValidDestinationAsync(transfer.ToLocationId, transfer.BranchDepartmentId))
            return "Select an active department in the destination branch.";

        transfer.Status = approve ? "Approved" : "Rejected";
        transfer.ReviewedById = adminId;
        transfer.ReviewedAt = DateTime.UtcNow;
        transfer.ReviewRemarks = remarks?.Trim();

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return null;
    }

    public async Task<string?> ExecuteAsync(long id, long userId, bool isAdmin, bool isDepartmentUser = false)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var transfer = await db.StockTransfers
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (transfer is null) return "Transfer request not found.";
        if (!isAdmin && transfer.RequestedById != userId) return "You cannot execute another user's request.";
        if (!isAdmin)
        {
            var access = new LocationAccess(db);
            var allowed = isDepartmentUser
                ? transfer.BranchDepartmentId.HasValue && await access.IsDepartmentAssignedAsync(userId, transfer.BranchDepartmentId.Value)
                : await access.IsAssignedAsync(userId, transfer.ToLocationId);
            if (!allowed) return "You are not assigned to this location.";
        }
        if (transfer.Status == "Transferred") return null;
        if (transfer.Status != "Approved") return "The transfer must be approved first.";

        if (!await db.Locations.AnyAsync(x => x.Id == transfer.FromLocationId && x.IsMain && x.IsActive))
            return "Main Location has changed. Please review the request.";

        if (!await IsValidDestinationAsync(transfer.ToLocationId, transfer.BranchDepartmentId))
            return "Select an active department in the destination branch.";

        if (transfer.Lines.Count == 0 || transfer.Lines.Any(x => x.Quantity <= 0))
            return "Invalid transfer items or quantities.";

        var outbound = transfer.Lines
            .Select(x => new StockChange(x.ItemId, -x.Quantity, "TRANSFER_OUT", x.Id))
            .ToArray();
        var inbound = transfer.Lines
            .Select(x => new StockChange(x.ItemId, x.Quantity, "TRANSFER_IN", x.Id))
            .ToArray();

        try
        {
            await movements.ApplyAsync(transfer.FromLocationId, outbound);
        }
        catch (InvalidOperationException)
        {
            return "Insufficient Main Location stock.";
        }

        await movements.ApplyAsync(transfer.ToLocationId, inbound, transfer.BranchDepartmentId);
        transfer.Status = "Transferred";
        transfer.ExecutedById = userId;
        transfer.ExecutedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return null;
    }
    private Task<bool> IsValidDestinationAsync(long locationId, long? branchDepartmentId) =>
        db.BranchDepartments.AnyAsync(x => x.Id == branchDepartmentId && x.LocationId == locationId &&
            x.IsActive && x.Department.IsActive && x.Location.IsActive && !x.Location.IsMain);
}
