using CBK.Data.Data;
using CBK.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public sealed record StockChange(long ItemId, decimal Quantity, string Type, long SourceId);

public sealed class StockMovementService(AppDbContext db)
{
    // Call only from a transaction owned by the posting workflow.
    public async Task ApplyAsync(long locationId, IReadOnlyList<StockChange> changes, long? branchDepartmentId = null)
    {
        if (changes.Count == 0)
            return;

        var itemIds = changes.Select(x => x.ItemId).Distinct().ToArray();
        var balances = await db.Stocks
            .Where(x => x.LocationId == locationId && x.BranchDepartmentId == branchDepartmentId && itemIds.Contains(x.ItemId))
            .ToDictionaryAsync(x => x.ItemId);

        foreach (var group in changes.GroupBy(x => x.ItemId))
        {
            var delta = group.Sum(x => x.Quantity);
            if (!balances.TryGetValue(group.Key, out var stock))
            {
                if (delta < 0)
                    throw new InvalidOperationException("Insufficient stock.");

                stock = new Stock { LocationId = locationId, BranchDepartmentId = branchDepartmentId, ItemId = group.Key };
                db.Stocks.Add(stock);
            }

            if (stock.Quantity + delta < 0)
                throw new InvalidOperationException("Insufficient stock.");

            stock.Quantity += delta;
            stock.Version++;
        }

        var timestamp = DateTime.UtcNow;
        foreach (var change in changes)
        {
            db.StockTransactions.Add(new StockTransaction
            {
                LocationId = locationId,
                BranchDepartmentId = branchDepartmentId,
                ItemId = change.ItemId,
                MovementType = change.Type,
                SourceId = change.SourceId,
                Quantity = change.Quantity,
                PostedAt = timestamp
            });
        }
    }
}
