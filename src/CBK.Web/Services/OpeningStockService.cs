using System.Data;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public sealed class OpeningStockService(AppDbContext db, StockMovementService movements)
{
    public async Task<(long Id, string? Error)> CreateDraftAsync(OpeningStockForm form)
    {
        var mainId = await db.Locations.AsNoTracking()
            .Where(x => x.IsMain && x.IsActive)
            .Select(x => x.Id)
            .SingleOrDefaultAsync();

        if (mainId == 0)
            return (0, "Configure one active Main Location first.");

        if (form.Lines.Count == 0)
            return (0, "Add at least one opening stock row.");

        var codes = form.Lines.Select(x => x.ItemCode?.Trim().ToUpperInvariant()).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToArray();
        var items = await db.Items.AsNoTracking()
            .Where(x => codes.Contains(x.Code))
            .Select(x => new { x.Id, x.Code })
            .ToDictionaryAsync(x => x.Code, x => x.Id);

        var draft = new OpeningStock
        {
            MainLocationId = mainId,
            EntryDate = form.EntryDate!.Value.Date,
            Remarks = form.Remarks?.Trim(),
            Lines = form.Lines.Select(line =>
            {
                var code = line.ItemCode?.Trim().ToUpperInvariant();
                return new OpeningStockDetail
                {
                    ItemCode = code,
                    ItemName = line.ItemName?.Trim(),
                    ItemId = code is not null && items.TryGetValue(code, out var itemId) ? itemId : null,
                    Quantity = line.Quantity,
                    Cost = line.Cost,
                    Sale = line.Sale
                };
            }).ToList()
        };

        db.OpeningStocks.Add(draft);
        await db.SaveChangesAsync();
        return (draft.Id, null);
    }

    public async Task<string?> PostAsync(long id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var draft = await db.OpeningStocks
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (draft is null)
            return "Opening stock entry not found.";

        if (draft.IsPosted)
            return null;

        if (!await db.Locations.AnyAsync(x => x.Id == draft.MainLocationId && x.IsMain && x.IsActive))
            return "Main Location is no longer active.";

        if (draft.Lines.Count == 0 ||
            draft.Lines.Any(x => x.ItemId is null || x.Quantity is null || x.Quantity <= 0))
            return "Fill valid item codes and positive quantities before posting.";

        var itemIds = draft.Lines.Select(x => x.ItemId!.Value).Distinct().ToArray();
        var activeCount = await db.Items.CountAsync(x => itemIds.Contains(x.Id) && x.IsActive);
        if (activeCount != itemIds.Length)
            return "One or more items are inactive or missing.";

        var changes = draft.Lines
            .Select(x => new StockChange(x.ItemId!.Value, x.Quantity!.Value, "OPENING", x.Id))
            .ToArray();

        await movements.ApplyAsync(draft.MainLocationId, changes);
        draft.IsPosted = true;
        draft.PostedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return null;
    }
}
