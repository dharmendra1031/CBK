using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CBK.Tests;

public sealed class InventoryWorkflowTests
{
    [Fact]
    public async Task OpeningStock_PreservesDraftAndPostsOnce()
    {
        await using var test = await TestDatabase.CreateAsync();
        var service = new OpeningStockService(test.Db, test.Movements);
        var form = new OpeningStockForm
        {
            EntryDate = DateTime.Today,
            Lines = [new OpeningStockLineForm()]
        };

        var (id, error) = await service.SaveDraftAsync(form);
        Assert.Null(error);
        Assert.True(id > 0);
        Assert.Empty(await test.Db.Stocks.ToListAsync());

        Assert.False((await service.PostAsync(id)).Posted);
        form.Id = id;
        form.Lines = [new OpeningStockLineForm { ItemCode = "ITEM-1", Quantity = 100m }];
        Assert.Null((await service.SaveDraftAsync(form)).Error);

        Assert.True((await service.PostAsync(id)).Posted);
        Assert.Equal(100m, await test.StockAtAsync(test.MainId));
        Assert.False((await service.PostAsync(id)).Posted);
        Assert.Equal(100m, await test.StockAtAsync(test.MainId));
        Assert.Equal(1, await test.Db.StockTransactions.CountAsync(x => x.MovementType == "OPENING"));
    }

    [Fact]
    public async Task Receiving_PartialThenFull_RejectsOverReceipt()
    {
        await using var test = await TestDatabase.CreateAsync();
        var (poId, error) = await new PurchaseOrderService(test.Db).CreateAsync(new PurchaseOrderForm
        {
            PoNo = "PO-1",
            PoDate = DateTime.Today,
            SupplierId = test.SupplierId,
            Lines = [new PurchaseOrderLineForm { ItemCode = "ITEM-1", Quantity = 100m }]
        });
        Assert.True(poId > 0);
        Assert.Null(error);

        var service = new ReceivingService(test.Db, test.Movements);
        var first = (await service.LoadPurchaseOrderAsync("PO-1"))!;
        first.Lines[0].Quantity = 40m;
        Assert.Null(await service.CreateDraftAsync(first));
        Assert.Equal(0m, await test.StockAtAsync(test.MainId));

        var firstId = await test.Db.Receivings.Select(x => x.Id).SingleAsync();
        Assert.Null(await service.PostAsync(firstId));
        Assert.Equal(40m, await test.StockAtAsync(test.MainId));
        Assert.Equal("Partially Received", (await test.Db.PurchaseOrders.SingleAsync()).Status);

        var second = (await service.LoadPurchaseOrderAsync("PO-1"))!;
        Assert.Equal(60m, second.Lines.Single().Remaining);
        second.Lines[0].Quantity = 60m;
        Assert.Null(await service.CreateDraftAsync(second));
        var secondId = await test.Db.Receivings.MaxAsync(x => x.Id);
        Assert.Null(await service.PostAsync(secondId));
        Assert.Equal(100m, await test.StockAtAsync(test.MainId));
        Assert.Equal("Fully Received", (await test.Db.PurchaseOrders.SingleAsync()).Status);

        Assert.Null(await service.PostAsync(secondId));
        Assert.Equal(100m, await test.StockAtAsync(test.MainId));

        var excessive = (await service.LoadPurchaseOrderAsync("PO-1"))!;
        excessive.Lines[0].Quantity = 1m;
        Assert.Null(await service.CreateDraftAsync(excessive));
        var excessiveId = await test.Db.Receivings.MaxAsync(x => x.Id);
        Assert.Equal("Receiving exceeds the remaining ordered quantity.", await service.PostAsync(excessiveId));
        Assert.Equal(100m, await test.StockAtAsync(test.MainId));
        Assert.Equal(2, await test.Db.StockTransactions.CountAsync(x => x.MovementType == "RECEIVING"));
    }

    [Fact]
    public async Task Transfer_ApprovalDoesNotMoveStock_ExecutionMovesOnce()
    {
        await using var test = await TestDatabase.CreateAsync();
        await test.SeedStockAsync(100m);
        var service = new StockTransferService(test.Db, test.Movements);
        var (id, error) = await service.RequestAsync(new StockTransferForm
        {
            ToLocationId = test.DestinationId,
            ItemCode = "ITEM-1",
            Quantity = 30m
        }, userId: 1);

        Assert.True(id > 0);
        Assert.Null(error);
        Assert.Equal(100m, await test.StockAtAsync(test.MainId));
        Assert.Equal(0m, await test.StockAtAsync(test.DestinationId));

        Assert.Null(await service.ReviewAsync(id, approve: true, adminId: 2, remarks: null));
        Assert.Equal(100m, await test.StockAtAsync(test.MainId));
        Assert.Null(await service.ExecuteAsync(id, userId: 1, isAdmin: false));
        Assert.Equal(70m, await test.StockAtAsync(test.MainId));
        Assert.Equal(30m, await test.StockAtAsync(test.DestinationId));

        Assert.Null(await service.ExecuteAsync(id, userId: 1, isAdmin: false));
        Assert.Equal(70m, await test.StockAtAsync(test.MainId));
        Assert.Equal(30m, await test.StockAtAsync(test.DestinationId));
        Assert.Equal(2, await test.Db.StockTransactions.CountAsync());
    }

    [Fact]
    public async Task Transfer_InsufficientStockLeavesBothLocationsUnchanged()
    {
        await using var test = await TestDatabase.CreateAsync();
        await test.SeedStockAsync(20m);
        var service = new StockTransferService(test.Db, test.Movements);
        var (id, error) = await service.RequestAsync(new StockTransferForm
        {
            ToLocationId = test.DestinationId,
            ItemCode = "ITEM-1",
            Quantity = 30m
        }, userId: 1);

        Assert.Null(error);
        Assert.Null(await service.ReviewAsync(id, true, adminId: 2, remarks: null));
        Assert.Equal("Insufficient Main Location stock.", await service.ExecuteAsync(id, 1, false));
        Assert.Equal(20m, await test.StockAtAsync(test.MainId));
        Assert.Equal(0m, await test.StockAtAsync(test.DestinationId));
        Assert.Equal("Approved", (await test.Db.StockTransfers.SingleAsync()).Status);
        Assert.Empty(await test.Db.StockTransactions.ToListAsync());
    }

    private sealed class TestDatabase(SqliteConnection connection, AppDbContext db,
        long mainId, long destinationId, long itemId, long supplierId) : IAsyncDisposable
    {
        public AppDbContext Db { get; } = db;
        public StockMovementService Movements { get; } = new(db);
        public long MainId { get; } = mainId;
        public long DestinationId { get; } = destinationId;
        public long ItemId { get; } = itemId;
        public long SupplierId { get; } = supplierId;

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
            var db = new AppDbContext(options);
            await db.Database.EnsureCreatedAsync();

            var main = new Location { EnglishName = "Main", ArabicName = "Main", IsMain = true };
            var destination = new Location { EnglishName = "Branch", ArabicName = "Branch" };
            var supplier = new Supplier { EnglishName = "Supplier", ArabicName = "Supplier" };
            var category = new Category { Code = "CAT", EnglishName = "Category", ArabicName = "Category" };
            var unit = new Unit { Code = "PCS", Name = "Piece" };
            var item = new Item { Code = "ITEM-1", EnglishName = "Item", Category = category, Unit = unit };

            var manager = new AppUser
            {
                UserName = "manager@example.local",
                Email = "manager@example.local"
            };
            db.AddRange(main, destination, supplier, item, manager);
            await db.SaveChangesAsync();
            db.UserClaims.Add(new IdentityUserClaim<long>
            {
                UserId = manager.Id,
                ClaimType = LocationAccess.ClaimType,
                ClaimValue = destination.Id.ToString()
            });
            await db.SaveChangesAsync();
            return new TestDatabase(connection, db, main.Id, destination.Id, item.Id, supplier.Id);
        }

        public async Task<decimal> StockAtAsync(long locationId) =>
            await Db.Stocks.AsNoTracking().Where(x => x.LocationId == locationId)
                .Select(x => (decimal?)x.Quantity).SingleOrDefaultAsync() ?? 0m;

        public async Task SeedStockAsync(decimal quantity)
        {
            Db.Stocks.Add(new Stock { LocationId = MainId, ItemId = ItemId, Quantity = quantity, Version = 1 });
            await Db.SaveChangesAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await Db.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
