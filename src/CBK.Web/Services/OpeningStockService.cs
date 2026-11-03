using System.Data;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public sealed class OpeningStockService(AppDbContext db, StockService stockService)
{
    public async Task<(long Id, string? Error)> SaveDraftAsync(OpeningStockForm form)
    {
        if (form.Lines.Count > 100)
            return (0, "An opening stock entry cannot exceed 100 lines.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var main = await db.Locations.AsNoTracking()
            .Where(x => x.IsMain && x.IsActive)
            .Select(x => new { x.Id })
            .Take(2)
            .ToListAsync();

        if (main.Count != 1)
            return (0, "Configure exactly one active Main Location before saving.");

        OpeningStock entry;
        if (form.Id == 0)
        {
            entry = new OpeningStock { MainLocationId = main[0].Id };
            db.OpeningStocks.Add(entry);
        }
        else
        {
            entry = await db.OpeningStocks.Include(x => x.Lines)
                .SingleOrDefaultAsync(x => x.Id == form.Id)
                ?? throw new InvalidOperationException("Opening stock entry was not found.");

            if (entry.IsPosted)
                return (0, "Posted opening stock cannot be edited.");

            db.OpeningStockDetails.RemoveRange(entry.Lines);
            entry.Lines.Clear();
        }

        var codes = form.Lines.Select(x => x.ItemCode?.Trim().ToUpperInvariant())
            .Where(x => !string.IsNullOrEmpty(x))
            .Distinct()
            .ToArray();

        var items = await db.Items.AsNoTracking()
            .Where(x => x.IsActive && codes.Contains(x.Code))
            .Select(x => new { x.Id, x.Code })
            .ToListAsync();

        var itemIds = items.ToDictionary(x => x.Code, x => x.Id);
        entry.EntryDate = form.EntryDate!.Value.Date;
        entry.Remarks = form.Remarks?.Trim();
        entry.MainLocationId = main[0].Id;

        entry.Lines = form.Lines.Select(line =>
        {
            var code = line.ItemCode?.Trim().ToUpperInvariant();
            return new OpeningStockDetail
            {
                ItemId = code != null && itemIds.TryGetValue(code, out var id) ? id : null,
                ItemCode = code,
                ItemName = line.ItemName?.Trim(),
                Quantity = line.Quantity,
                Cost = line.Cost,
                Sale = line.Sale
            };
        }).ToList();

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (entry.Id, null);
    }

    public async Task<(bool Posted, string? Error)> PostAsync(long id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var entry = await db.OpeningStocks.Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.Id == id);

        if (entry is null)
            return (false, "Opening stock entry was not found.");
        if (entry.IsPosted)
            return (false, "This opening stock entry is already posted.");
        if (entry.Lines.Count == 0 ||
            entry.Lines.Any(x => !x.ItemId.HasValue || x.Quantity is null || x.Quantity <= 0))
        {
            return (false, "Every line must have a valid active item and quantity greater than zero.");
        }

        var mainExists = await db.Locations.AnyAsync(x =>
            x.Id == entry.MainLocationId && x.IsMain && x.IsActive);
        if (!mainExists)
            return (false, "Main Location is no longer active.");

        var itemIds = entry.Lines.Select(x => x.ItemId!.Value).Distinct().ToArray();
        var activeCount = await db.Items.CountAsync(x => itemIds.Contains(x.Id) && x.IsActive);
        if (activeCount != itemIds.Length)
            return (false, "One or more items are inactive.");

        var now = DateTime.UtcNow;
        foreach (var group in entry.Lines.GroupBy(x => x.ItemId!.Value).OrderBy(x => x.Key))
        {
            var quantity = group.Sum(x => x.Quantity!.Value);
            await stockService.ChangeAsync(entry.MainLocationId, group.Key, quantity);
            db.StockTransactions.Add(new StockTransaction
            {
                LocationId = entry.MainLocationId,
                ItemId = group.Key,
                MovementType = "OPENING",
                Quantity = quantity,
                PostedAt = now,
                SourceId = entry.Id
            });
        }

        entry.IsPosted = true;
        entry.PostedAt = now;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (true, null);
    }
}
