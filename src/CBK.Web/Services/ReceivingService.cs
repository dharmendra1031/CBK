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
                x.Status,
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
            .Where(x => x.PurchaseOrderDetailId.HasValue && lineIds.Contains(x.PurchaseOrderDetailId.Value) && x.Receiving.IsPosted)
            .GroupBy(x => x.PurchaseOrderDetailId)
            .Select(group => new { Id = group.Key!.Value, Quantity = group.Sum(x => x.Quantity) })
            .ToDictionaryAsync(x => x.Id, x => x.Quantity);

        return new ReceivingForm
        {
            PurchaseOrderId = po.Id,
            PoNumber = po.PoNumber,
            SupplierName = po.SupplierName,
            Status = po.Status,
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

    public async Task<string?> CreateDraftAsync(ReceivingForm form, long? draftId = null)
    {
        if (await db.PurchaseOrders.AnyAsync(x => x.Id == form.PurchaseOrderId && x.Status == "Closed"))
            return "This purchase order is closed.";

        var poLines = await db.PurchaseOrderDetails.AsNoTracking()
            .Where(x => x.PurchaseOrderId == form.PurchaseOrderId)
            .Select(x => new { x.Id, x.Quantity, x.Item.IsActive })
            .ToListAsync();

        if (poLines.Count == 0)
            return "Select a valid purchase order.";

        var requested = form.Lines.Where(x => x.Quantity > 0).ToList();
        if (requested.Count == 0)
            return "Enter a positive receiving quantity for at least one item.";

        var allowed = poLines.ToDictionary(x => x.Id);
        if (requested.Any(x => !allowed.ContainsKey(x.PurchaseOrderDetailId)) ||
            requested.Select(x => x.PurchaseOrderDetailId).Distinct().Count() != requested.Count)
            return "Invalid or duplicated purchase order item.";

        if (requested.Any(x => !allowed[x.PurchaseOrderDetailId].IsActive))
            return "One or more items are missing or inactive.";
        var requestedIds = requested.Select(x => x.PurchaseOrderDetailId).ToArray();
        var received = await db.ReceivingDetails.AsNoTracking()
            .Where(x => x.PurchaseOrderDetailId.HasValue && requestedIds.Contains(x.PurchaseOrderDetailId.Value) && x.Receiving.IsPosted)
            .GroupBy(x => x.PurchaseOrderDetailId)
            .Select(x => new { Id = x.Key!.Value, Quantity = x.Sum(y => y.Quantity) })
            .ToDictionaryAsync(x => x.Id, x => x.Quantity);
        if (requested.Any(x => x.Quantity!.Value > allowed[x.PurchaseOrderDetailId].Quantity - received.GetValueOrDefault(x.PurchaseOrderDetailId)))
            return "Receiving exceeds the remaining ordered quantity.";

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

        return await SaveDraftAsync(receiving, draftId);
    }

    public async Task<string?> CreateDirectDraftAsync(DirectReceivingForm form, long? draftId = null)
    {
        if (!form.ReceivingDate.HasValue)
            return "Select a receiving date.";

        if (!await db.Suppliers.AnyAsync(x => x.Id == form.SupplierId && x.IsActive))
            return "Select an active supplier.";

        if (form.Lines.Count == 0 || form.Lines.Any(x =>
            string.IsNullOrWhiteSpace(x.ItemCode) || x.Quantity is null or <= 0 ||
            x.Quantity > 999999999999999.999m || x.Cost is < 0 || x.Sale is < 0))
            return "Enter valid items, quantities and prices.";

        var codes = form.Lines.Select(x => x.ItemCode.Trim().ToUpperInvariant()).ToArray();
        if (codes.Distinct(StringComparer.Ordinal).Count() != codes.Length)
            return "Each item can be added only once per receiving.";

        var items = await db.Items.AsNoTracking()
            .Where(x => x.IsActive && codes.Contains(x.Code))
            .Select(x => new { x.Code, x.Id })
            .ToDictionaryAsync(x => x.Code, x => x.Id);

        if (items.Count != codes.Length)
            return "One or more items are missing or inactive.";

        return await SaveDraftAsync(new Receiving
        {
            SupplierId = form.SupplierId,
            ReceivingDate = form.ReceivingDate.Value.Date,
            Remarks = form.Remarks?.Trim(),
            Lines = form.Lines.Select((line, index) => new ReceivingDetail
            {
                ItemId = items[codes[index]],
                Quantity = line.Quantity!.Value,
                Cost = line.Cost,
                Sale = line.Sale
            }).ToList()
        }, draftId);
    }

    private async Task<string?> SaveDraftAsync(Receiving proposed, long? draftId)
    {
        if (!draftId.HasValue)
        {
            db.Receivings.Add(proposed);
            await db.SaveChangesAsync();
            return null;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var draft = await db.Receivings.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == draftId.Value);
        if (draft is null) return "Receiving not found.";
        if (draft.IsPosted || await HasPostedHistoryAsync(draft))
            return "Posted receiving cannot be changed or discarded.";
        if (draft.PurchaseOrderId != proposed.PurchaseOrderId)
            return "The purchase order of a saved draft cannot be changed.";

        draft.ReceivingDate = proposed.ReceivingDate;
        draft.Remarks = proposed.Remarks;
        draft.SupplierId = proposed.SupplierId;
        // Update the header even for a line-only edit, so concurrent posting
        // and editing conflict on the same receiving row.
        db.Entry(draft).Property(x => x.Remarks).IsModified = true;
        db.ReceivingDetails.RemoveRange(draft.Lines);
        draft.Lines = proposed.Lines;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }

    public async Task<string?> DiscardDraftAsync(long id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var draft = await db.Receivings.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id);
        if (draft is null) return "Receiving not found.";
        if (draft.IsPosted || await HasPostedHistoryAsync(draft))
            return "Posted receiving cannot be changed or discarded.";
        db.Receivings.Remove(draft);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }

    private Task<bool> HasPostedHistoryAsync(Receiving draft)
    {
        var ids = draft.Lines.Select(x => x.Id).ToArray();
        return db.StockTransactions.AnyAsync(x => x.MovementType == "RECEIVING" && ids.Contains(x.SourceId));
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

        if (receiving.Lines.Count == 0 || receiving.Lines.Any(x => x.Quantity <= 0))
            return "Invalid receiving quantities.";

        StockChange[] changes;
        if (receiving.PurchaseOrderId is null)
        {
            if (receiving.SupplierId is null ||
                !await db.Suppliers.AnyAsync(x => x.Id == receiving.SupplierId && x.IsActive) ||
                receiving.Lines.Any(x => x.ItemId is null || x.PurchaseOrderDetailId is not null) ||
                receiving.Lines.Select(x => x.ItemId).Distinct().Count() != receiving.Lines.Count)
                return "Invalid direct receiving items.";

            var itemIds = receiving.Lines.Select(x => x.ItemId!.Value).ToArray();
            if (await db.Items.CountAsync(x => x.IsActive && itemIds.Contains(x.Id)) != itemIds.Length)
                return "One or more items are missing or inactive.";

            changes = receiving.Lines
                .Select(x => new StockChange(x.ItemId!.Value, x.Quantity, "RECEIVING", x.Id))
                .ToArray();
        }
        else
        {
            var po = await db.PurchaseOrders
                .Include(x => x.Lines)
                .FirstOrDefaultAsync(x => x.Id == receiving.PurchaseOrderId.Value);

            if (po is null)
                return "Purchase order not found.";

            var poLines = po.Lines.ToDictionary(x => x.Id);
            if (receiving.Lines.Any(x => x.PurchaseOrderDetailId is null ||
                !poLines.ContainsKey(x.PurchaseOrderDetailId.Value) || x.ItemId is not null) ||
                receiving.Lines.Select(x => x.PurchaseOrderDetailId).Distinct().Count() != receiving.Lines.Count)
                return "Invalid receiving items.";

            var itemIds = receiving.Lines.Select(x => poLines[x.PurchaseOrderDetailId!.Value].ItemId).Distinct().ToArray();
            if (await db.Items.CountAsync(x => x.IsActive && itemIds.Contains(x.Id)) != itemIds.Length)
                return "One or more items are missing or inactive.";

            var poLineIds = poLines.Keys.ToArray();
            var received = await db.ReceivingDetails.AsNoTracking()
                .Where(x => x.PurchaseOrderDetailId.HasValue &&
                    poLineIds.Contains(x.PurchaseOrderDetailId.Value) && x.Receiving.IsPosted)
                .GroupBy(x => x.PurchaseOrderDetailId)
                .Select(group => new { Id = group.Key!.Value, Quantity = group.Sum(x => x.Quantity) })
                .ToDictionaryAsync(x => x.Id, x => x.Quantity);

            var current = receiving.Lines.ToDictionary(x => x.PurchaseOrderDetailId!.Value, x => x.Quantity);
            foreach (var line in po.Lines)
            {
                var remaining = line.Quantity - received.GetValueOrDefault(line.Id);
                if (remaining < current.GetValueOrDefault(line.Id))
                    return "Receiving exceeds the remaining ordered quantity.";
            }

            changes = receiving.Lines
                .Select(x => new StockChange(poLines[x.PurchaseOrderDetailId!.Value].ItemId, x.Quantity, "RECEIVING", x.Id))
                .ToArray();

            po.Status = po.Lines.All(x =>
                received.GetValueOrDefault(x.Id) + current.GetValueOrDefault(x.Id) == x.Quantity)
                ? "Closed" : "Open";
        }

        var detailIds = changes.Select(x => x.SourceId).ToArray();
        if (await db.StockTransactions.AsNoTracking().AnyAsync(x =>
            x.LocationId == mainId && x.MovementType == "RECEIVING" && detailIds.Contains(x.SourceId)))
            return "Receiving conflicts with existing stock history. Contact an administrator to reconcile the data.";

        await movements.ApplyAsync(mainId, changes);
        receiving.IsPosted = true;
        receiving.PostedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }
}
