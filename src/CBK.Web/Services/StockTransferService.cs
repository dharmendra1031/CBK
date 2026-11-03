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

        if (main == form.ToLocationId ||
            !await db.Locations.AnyAsync(x => x.Id == form.ToLocationId && x.IsActive && !x.IsMain))
            return (0, "Select an active destination other than Main Location.");

        var itemCode = form.ItemCode.Trim().ToUpperInvariant();
        var itemId = await db.Items.AsNoTracking()
            .Where(x => x.Code == itemCode && x.IsActive)
            .Select(x => x.Id)
            .FirstOrDefaultAsync();
        if (itemId == 0)
            return (0, "Enter a valid active item code.");

        var transfer = new StockTransfer
        {
            FromLocationId = main,
            ToLocationId = form.ToLocationId,
            RequestedById = userId,
            RequestedAt = DateTime.UtcNow,
            Remarks = form.Remarks?.Trim(),
            Lines = [new StockTransferDetail { ItemId = itemId, Quantity = form.Quantity }]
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

        transfer.Status = approve ? "Approved" : "Rejected";
        transfer.ReviewedById = adminId;
        transfer.ReviewedAt = DateTime.UtcNow;
        transfer.ReviewRemarks = remarks?.Trim();

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return null;
    }

    public async Task<string?> ExecuteAsync(long id, long userId, bool isAdmin)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var transfer = await db.StockTransfers
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (transfer is null) return "Transfer request not found.";
        if (!isAdmin && transfer.RequestedById != userId) return "You cannot execute another user's request.";
        if (!isAdmin && !await db.UserClaims.AnyAsync(x => x.UserId == userId &&
            x.ClaimType == LocationAccess.ClaimType && x.ClaimValue == transfer.ToLocationId.ToString()))
            return "You are not assigned to this location.";
        if (transfer.Status == "Transferred") return null;
        if (transfer.Status != "Approved") return "The transfer must be approved first.";

        if (!await db.Locations.AnyAsync(x => x.Id == transfer.FromLocationId && x.IsMain && x.IsActive))
            return "Main Location has changed. Please review the request.";

        if (!await db.Locations.AnyAsync(x => x.Id == transfer.ToLocationId && x.IsActive && !x.IsMain))
            return "The destination is no longer active.";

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

        await movements.ApplyAsync(transfer.ToLocationId, inbound);
        transfer.Status = "Transferred";
        transfer.ExecutedById = userId;
        transfer.ExecutedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return null;
    }
}
