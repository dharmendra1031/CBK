using System.Data;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public sealed class ReceivingService(AppDbContext db, StockMovementService movements)
{
    public async Task<ReceivingForm?> LoadPurchaseOrderAsync(string poNumber)
    {
        var po = await db.PurchaseOrders.AsNoTracking()
            .Where(x => x.PoNumber == poNumber)
            .Select(x => new
            {
                x.Id,
                x.PoNumber,
                SupplierName = x.Supplier.EnglishName,
                Lines = x.Lines.Select(line => new
                {
                    line.Id, line.Quantity, line.Cost, line.Sale, ItemCode = line.Item.Code
                }).ToList()
            }).FirstOrDefaultAsync();

        if (po is null)
            return null;

        var lineIds = po.Lines.Select(x => x.Id).ToArray();
        var received = await db.ReceivingDetails.AsNoTracking()
            .Where(x => lineIds.Contains(x.PurchaseOrderDetailId) && x.Receiving.IsPosted)
            .GroupBy(x => x.PurchaseOrderDetailId)
            .Select(group => new { Id = group.Key, Quantity = group.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.Id, x => x.Quantity);

        return new ReceivingForm
        {
            PurchaseOrderId = po.Id,
            PoNumber = po.PoNumber,
            SupplierName = po.SupplierName,
            Lines = po.Lines.Select(line =>
            {
                var done = received.GetValueOrDefault(line.Id);
                return new ReceivingLineForm
                {
                    PurchaseOrderDetailId = line.Id,
                    ItemCode = line.ItemCode,
                    Ordered = line.Quantity,
                    Received = done,
                    Remaining = line.Quantity - done,
                    Cost = line.Cost,
                    Sale = line.Sale
                };
            }).ToList()
        };
    }

    public async Task<string?> CreateDraftAsync(ReceivingForm form)
    {
        var poLines = await db.PurchaseOrderDetails.AsNoTracking()
            .Where(x => x.PurchaseOrderId == form.PurchaseOrderId)
            .Select(x => x.Id)
            .ToListAsync();

        if (poLines.Count == 0)
            return "Select a valid purchase order.";

        var requested = form.Lines.Where(x => x.Quantity > 0).ToList();
        if (requested.Count == 0)
            return "Enter a positive receiving quantity for at least one item.";

        var allowed = poLines.ToHashSet();
        if (requested.Any(x => !allowed.Contains(x.PurchaseOrderDetailId)) ||
            requested.Select(x => x.PurchaseOrderDetailId).Distinct().Count() != requested.Count)
            return "Invalid or duplicated purchase order item.";

        var receiving = new Receiving
        {
            PurchaseOrderId = form.PurchaseOrderId,
            ReceivingDate = form.ReceivingDate!.Value.Date,
            Remarks = form.Remarks?.Trim(),
            Lines = requested.Select(x => new ReceivingDetail
            {
                PurchaseOrderDetailId = x.PurchaseOrderDetailId,
                Quantity = x.Quantity!.Value,
                Cost = x.Cost,
                Sale = x.Sale
            }).ToList()
        };

        db.Receivings.Add(receiving);
        await db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> PostAsync(long id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var receiving = await db.Receivings.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id);
        if (receiving is null)
            return "Receiving not found.";
        if (receiving.IsPosted)
            return null;

        var mainId = await db.Locations.AsNoTracking()
            .Where(x => x.IsMain && x.IsActive).Select(x => x.Id).SingleOrDefaultAsync();

        if (mainId == 0)
            return "Configure one active Main Location first.";

        var po = await db.PurchaseOrders
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == receiving.PurchaseOrderId);

        if (po is null || receiving.Lines.Count == 0)
            return "Purchase order details not found.";

        var poLines = po.Lines.ToDictionary(x => x.Id);
        if (receiving.Lines.Any(x => !poLines.ContainsKey(x.PurchaseOrderDetailId) || x.Quantity <= 0))
            return "Invalid receiving quantities.";

        var poLineIds = poLines.Keys.ToArray();
        var received = await db.ReceivingDetails.AsNoTracking()
            .Where(x => poLineIds.Contains(x.PurchaseOrderDetailId) && x.Receiving.IsPosted)
            .GroupBy(x => x.PurchaseOrderDetailId)
            .Select(group => new { Id = group.Key, Quantity = group.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.Id, x => x.Quantity);

        var current = receiving.Lines.GroupBy(x => x.PurchaseOrderDetailId)
            .ToDictionary(group => group.Key, group => group.Sum(x => x.Quantity));

        foreach (var line in po.Lines)
        {
            var remaining = line.Quantity - received.GetValueOrDefault(line.Id);
            if (remaining < current.GetValueOrDefault(line.Id))
                return "Receiving exceeds the remaining ordered quantity.";
        }

        var changes = receiving.Lines
            .Select(x => new StockChange(poLines[x.PurchaseOrderDetailId].ItemId, x.Quantity, "RECEIVING", x.Id))
            .ToArray();

        await movements.ApplyAsync(mainId, changes);
        receiving.IsPosted = true;
        receiving.PostedAt = DateTime.UtcNow;
        po.Status = po.Lines.All(x => received.GetValueOrDefault(x.Id) + current.GetValueOrDefault(x.Id) == x.Quantity)
            ? "Fully Received"
            : "Partially Received";

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }
}
