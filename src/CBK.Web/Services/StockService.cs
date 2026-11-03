using CBK.Data.Data;
using CBK.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public sealed class StockService(AppDbContext db)
{
    public async Task ChangeAsync(long locationId, long itemId, decimal change)
    {
        var stock = await db.Stocks.SingleOrDefaultAsync(x =>
            x.LocationId == locationId && x.ItemId == itemId);

        if (stock is null)
        {
            if (change < 0)
                throw new InvalidOperationException("Insufficient stock.");

            db.Stocks.Add(new Stock
            {
                LocationId = locationId,
                ItemId = itemId,
                Quantity = change,
                Version = 1
            });
            return;
        }

        if (stock.Quantity + change < 0)
            throw new InvalidOperationException("Insufficient stock.");

        stock.Quantity += change;
        stock.Version++;
    }
}
