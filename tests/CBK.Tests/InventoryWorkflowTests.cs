using System.Security.Claims;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Controllers;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CBK.Tests;

public sealed class InventoryWorkflowTests
{
    [Fact]
    public async Task Dashboard_UsesLiveCountsAndAssignedLocations()
    {
        await using var test = await TestDatabase.CreateAsync();
        await test.SeedStockAsync(20m);
        var managerId = await test.Db.Users.Select(x => x.Id).SingleAsync();

        async Task<DashboardSummary> Summary(string role)
        {
            var user = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, managerId.ToString()), new Claim(ClaimTypes.Role, role)], "Test"));
            var controller = new HomeController(test.Db, new LocationAccess(test.Db))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = user } }
            };
            return ((ViewResult)await controller.Index()).Model as DashboardSummary
                ?? throw new InvalidOperationException("Dashboard model was missing.");
        }

        var admin = await Summary("Admin");
        Assert.Equal(2, admin.Cards.Single(x => x.Label == "Total Locations").Value);
        Assert.Equal(1, admin.Cards.Single(x => x.Label == "Main Location Stock Items").Value);
        Assert.Equal(0, admin.Cards.Single(x => x.Label == "Low Stock Items").Value);

        var manager = await Summary("LocationManager");
        Assert.Equal(1, manager.Cards.Single(x => x.Label == "Assigned Locations").Value);
        Assert.DoesNotContain(manager.Cards, x => x.Label == "Main Location Stock Items");
        Assert.Equal(0, manager.Cards.Single(x => x.Label == "Low Stock Items").Value);
        Assert.Equal(0, manager.Cards.Single(x => x.Label == "Stocked Items").Value);
        Assert.DoesNotContain(manager.Cards, x => x.Label == "Total Suppliers");
        Assert.DoesNotContain(manager.Cards, x => x.Label == "Pending Purchase Orders");
        Assert.False(manager.CanUseMainLocation);
    }

    [Fact]
    public async Task Reports_ReconcilePartialReceivingAndTransfer()
    {
        await using var test = await TestDatabase.CreateAsync();
        var opening = new OpeningStockService(test.Db, test.Movements);
        var (openingId, openingError) = await opening.SaveDraftAsync(new OpeningStockForm
        {
            EntryDate = DateTime.Today,
            Lines = [new OpeningStockLineForm { ItemCode = "ITEM-1", Quantity = 100m }]
        });
        Assert.Null(openingError);
        Assert.True((await opening.PostAsync(openingId)).Posted);

        var (poId, poError) = await new PurchaseOrderService(test.Db).CreateAsync(new PurchaseOrderForm
        {
            PoNo = "PO-REPORT", PoDate = DateTime.Today, SupplierId = test.SupplierId,
            Lines = [new PurchaseOrderLineForm { ItemCode = "ITEM-1", Quantity = 20m, Cost = 1.5m }]
        });
        Assert.Null(poError);
        Assert.True(poId > 0);
        var receiving = new ReceivingService(test.Db, test.Movements);
        foreach (var quantity in new[] { 5m, 15m })
        {
            var form = (await receiving.LoadPurchaseOrderAsync("PO-REPORT"))!;
            form.Lines[0].Quantity = quantity;
            Assert.Null(await receiving.CreateDraftAsync(form));
            Assert.Null(await receiving.PostAsync(await test.Db.Receivings.MaxAsync(x => x.Id)));
        }

        var transfers = new StockTransferService(test.Db, test.Movements);
        var (transferId, transferError) = await transfers.RequestAsync(new StockTransferForm
        {
            ToLocationId = test.DestinationId, BranchDepartmentId = test.DestinationDepartmentId,
            Lines = [new StockTransferLineForm { ItemCode = "ITEM-1", Quantity = 30m }]
        }, userId: 1);
        Assert.Null(transferError);
        Assert.Null(await transfers.ReviewAsync(transferId, true, adminId: 2, remarks: null));
        Assert.Null(await transfers.ExecuteAsync(transferId, userId: 1, isAdmin: true));

        var reports = new ReportService(test.Db);
        async Task<ReportTable> Get(string type) => await reports.GenerateAsync(type, new ReportFilters(), null, null);
        var stock = await Get("stock");
        Assert.Equal(2, stock.Rows.Count);
        Assert.Contains(stock.Rows, x => x[0] == "Main" && x[5] == "100" && x[6] == "20" &&
            x[7] == "-30" && x[8] == "0" && x[9] == "90");
        Assert.Contains(stock.Rows, x => x[0] == "Branch / IT" && x[8] == "0" && x[9] == "30");
        Assert.Single((await Get("opening")).Rows);
        Assert.Single((await Get("purchase")).Rows);
        Assert.Equal(2, (await Get("receiving")).Rows.Count);
        Assert.Single((await Get("transfer")).Rows);
        Assert.Equal(2, (await Get("location")).Rows.Count);
        Assert.Single((await Get("supplier")).Rows);
        var assignedStock = await reports.GenerateAsync("stock", new ReportFilters(), [test.DestinationId], requesterId: 1);
        Assert.Single(assignedStock.Rows);
        Assert.Equal("Branch / IT", assignedStock.Rows[0][0]);
        var assignedTransfers = await reports.GenerateAsync("transfer", new ReportFilters(), [test.DestinationId], requesterId: 1);
        Assert.Single(assignedTransfers.Rows);
    }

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
    public async Task OpeningStockDiscard_ProtectsPostedInventory()
    {
        await using var test = await TestDatabase.CreateAsync();
        var service = new OpeningStockService(test.Db, test.Movements);
        var form = new OpeningStockForm { EntryDate = DateTime.Today,
            Lines = [new OpeningStockLineForm { ItemCode = "ITEM-1", Quantity = 5m }] };
        var (id, error) = await service.SaveDraftAsync(form);
        Assert.Null(error);
        Assert.Null(await service.DiscardDraftAsync(id));
        Assert.Empty(await test.Db.OpeningStocks.ToListAsync());
        Assert.Empty(await test.Db.OpeningStockDetails.ToListAsync());
        Assert.Empty(await test.Db.StockTransactions.ToListAsync());
        (id, error) = await service.SaveDraftAsync(form);
        Assert.Null(error);
        Assert.True((await service.PostAsync(id)).Posted);
        Assert.NotNull(await service.DiscardDraftAsync(id));
        Assert.Equal(5m, await test.StockAtAsync(test.MainId));
        var stock = new StockController(test.Db, new LocationAccess(test.Db))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, "Admin")], "Test"))
            }}
        };
        var history = Assert.IsType<StockHistory>(Assert.IsType<ViewResult>(
            await stock.History(test.ItemId, test.MainId)).Model);
        Assert.Equal(5m, history.Balance);
        Assert.Equal(id, Assert.Single(history.Rows).VoucherId);
        stock.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, "LocationManager"), new Claim(ClaimTypes.NameIdentifier, "987")], "Test"));
        Assert.IsType<NotFoundResult>(await stock.History(test.ItemId, test.MainId));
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
        Assert.Equal("Open", (await test.Db.PurchaseOrders.SingleAsync()).Status);

        var second = (await service.LoadPurchaseOrderAsync("PO-1"))!;
        Assert.Equal(60m, second.Lines.Single().Remaining);
        second.Lines[0].Quantity = 60m;
        Assert.Null(await service.CreateDraftAsync(second));
        var secondId = await test.Db.Receivings.MaxAsync(x => x.Id);
        Assert.Null(await service.PostAsync(secondId));
        Assert.Equal(100m, await test.StockAtAsync(test.MainId));
        Assert.Equal("Closed", (await test.Db.PurchaseOrders.SingleAsync()).Status);

        Assert.Null(await service.PostAsync(secondId));
        Assert.Equal(100m, await test.StockAtAsync(test.MainId));

        var excessive = (await service.LoadPurchaseOrderAsync("PO-1"))!;
        excessive.Lines[0].Quantity = 1m;
        Assert.Equal("This purchase order is closed.", await service.CreateDraftAsync(excessive));
        Assert.Equal(2, await test.Db.Receivings.CountAsync());
        Assert.Equal(100m, await test.StockAtAsync(test.MainId));
        Assert.Equal(2, await test.Db.StockTransactions.CountAsync(x => x.MovementType == "RECEIVING"));
    }

    [Fact]
    public async Task ReceivingDraft_EditDiscardAndPostedProtection()
    {
        await using var test = await TestDatabase.CreateAsync();
        var service = new ReceivingService(test.Db, test.Movements);
        var form = new DirectReceivingForm
        {
            SupplierId = test.SupplierId,
            ReceivingDate = DateTime.Today,
            Lines = [new DirectReceivingLineForm { ItemCode = "ITEM-1", Quantity = 5m }]
        };
        Assert.Null(await service.CreateDirectDraftAsync(form));
        var id = await test.Db.Receivings.Select(x => x.Id).SingleAsync();
        form.Lines[0].Quantity = 12m;
        Assert.Null(await service.CreateDirectDraftAsync(form, id));
        Assert.Equal(12m, await test.Db.ReceivingDetails.Select(x => x.Quantity).SingleAsync());
        Assert.Equal(0m, await test.StockAtAsync(test.MainId));
        Assert.Empty(await test.Db.StockTransactions.ToListAsync());
        Assert.Null(await service.DiscardDraftAsync(id));
        Assert.Empty(await test.Db.Receivings.ToListAsync());
        Assert.Empty(await test.Db.ReceivingDetails.ToListAsync());
        Assert.Null(await service.CreateDirectDraftAsync(form));
        id = await test.Db.Receivings.Select(x => x.Id).SingleAsync();
        Assert.Null(await service.PostAsync(id));
        Assert.NotNull(await service.CreateDirectDraftAsync(form, id));
        Assert.NotNull(await service.DiscardDraftAsync(id));
        Assert.Equal(12m, await test.StockAtAsync(test.MainId));
        Assert.Single(await test.Db.StockTransactions.ToListAsync());
    }

    [Fact]
    public async Task DirectReceiving_PostsOnce_AndDoesNotCreatePurchaseOrder()
    {
        await using var test = await TestDatabase.CreateAsync();
        var service = new ReceivingService(test.Db, test.Movements);

        var form = new DirectReceivingForm
        {
            SupplierId = test.SupplierId,
            ReceivingDate = DateTime.Today,
            Lines = [new() { ItemCode = "ITEM-1", Quantity = 15m, Cost = 2m }]
        };

        Assert.Null(await service.CreateDirectDraftAsync(form));
        var receiving = await test.Db.Receivings.SingleAsync();
        Assert.Null(receiving.PurchaseOrderId);
        Assert.Equal(test.SupplierId, receiving.SupplierId);
        Assert.False(receiving.IsPosted);
        Assert.Equal(0m, await test.StockAtAsync(test.MainId));

        Assert.Null(await service.PostAsync(receiving.Id));
        Assert.Null(await service.PostAsync(receiving.Id));
        Assert.Equal(15m, await test.StockAtAsync(test.MainId));
        Assert.Empty(await test.Db.PurchaseOrders.ToListAsync());
        Assert.Single(await test.Db.StockTransactions.ToListAsync());

        var report = await new ReportService(test.Db).GenerateAsync("receiving", new ReportFilters(), null, null);
        Assert.Single(report.Rows);
        Assert.Contains("Direct", report.Rows[0]);
    }

    [Fact]
    public async Task DirectReceiving_RejectsInvalidAndDuplicateItems()
    {
        await using var test = await TestDatabase.CreateAsync();
        var service = new ReceivingService(test.Db, test.Movements);

        var form = new DirectReceivingForm
        {
            SupplierId = test.SupplierId,
            ReceivingDate = DateTime.Today,
            Lines = [
                new() { ItemCode = "ITEM-1", Quantity = 5m },
                new() { ItemCode = "item-1", Quantity = 5m }
            ]
        };

        Assert.Equal("Each item can be added only once per receiving.",
            await service.CreateDirectDraftAsync(form));
        Assert.Empty(await test.Db.Receivings.ToListAsync());

        form.Lines = [new() { ItemCode = "NO-SUCH-ITEM", Quantity = 2m }];
        Assert.Equal("One or more items are missing or inactive.",
            await service.CreateDirectDraftAsync(form));
        Assert.Empty(await test.Db.Receivings.ToListAsync());
    }

    [Fact]
    public async Task Receiving_RejectsStaleLedgerSourceWithoutChangingStock()
    {
        await using var test = await TestDatabase.CreateAsync();
        var service = new ReceivingService(test.Db, test.Movements);
        Assert.Null(await service.CreateDirectDraftAsync(new DirectReceivingForm
        {
            SupplierId = test.SupplierId,
            ReceivingDate = DateTime.Today,
            Lines = [new() { ItemCode = "ITEM-1", Quantity = 5m }]
        }));

        var receiving = await test.Db.Receivings.Include(x => x.Lines).SingleAsync();
        test.Db.StockTransactions.Add(new StockTransaction
        {
            LocationId = test.MainId,
            ItemId = test.ItemId,
            MovementType = "RECEIVING",
            SourceId = receiving.Lines.Single().Id,
            Quantity = 1m,
            PostedAt = DateTime.UtcNow
        });
        await test.Db.SaveChangesAsync();

        Assert.Equal("Receiving conflicts with existing stock history. Contact an administrator to reconcile the data.",
            await service.PostAsync(receiving.Id));
        Assert.False((await test.Db.Receivings.SingleAsync()).IsPosted);
        Assert.Empty(await test.Db.Stocks.ToListAsync());
        Assert.Single(await test.Db.StockTransactions.ToListAsync());
    }

    [Fact]
    public async Task Transfer_ApprovalDoesNotMoveStock_ExecutionMovesOnce()
    {
        await using var test = await TestDatabase.CreateAsync();
        await test.SeedStockAsync(100m);
        var service = new StockTransferService(test.Db, test.Movements);
        var (id, error) = await service.RequestAsync(new StockTransferForm
        {
            ToLocationId = test.DestinationId, BranchDepartmentId = test.DestinationDepartmentId,
            Lines = [new StockTransferLineForm { ItemCode = "ITEM-1", Quantity = 30m }]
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
    public async Task Transfer_RequestRejectsInsufficientStockBeforeSaving()
    {
        await using var test = await TestDatabase.CreateAsync();
        await test.SeedStockAsync(20m);
        var service = new StockTransferService(test.Db, test.Movements);
        var (id, error) = await service.RequestAsync(new StockTransferForm
        {
            ToLocationId = test.DestinationId, BranchDepartmentId = test.DestinationDepartmentId,
            Lines = [new StockTransferLineForm { ItemCode = "ITEM-1", Quantity = 30m }]
        }, userId: 1);

        Assert.Equal(0, id);
        Assert.Contains("Insufficient Main Location stock for ITEM-1", error);
        Assert.Empty(await test.Db.StockTransfers.ToListAsync());
        Assert.Equal(20m, await test.StockAtAsync(test.MainId));
        Assert.Equal(0m, await test.StockAtAsync(test.DestinationId));
        Assert.Empty(await test.Db.StockTransactions.ToListAsync());

        var (exactId, exactError) = await service.RequestAsync(new StockTransferForm
        {
            ToLocationId = test.DestinationId, BranchDepartmentId = test.DestinationDepartmentId,
            Lines = [new StockTransferLineForm { ItemCode = "ITEM-1", Quantity = 20m }]
        }, userId: 1);

        Assert.True(exactId > 0);
        Assert.Null(exactError);
        Assert.Equal(20m, await test.StockAtAsync(test.MainId));
    }

    [Fact]
    public async Task Transfer_RequestRejectsItemWithZeroStock()
    {
        await using var test = await TestDatabase.CreateAsync();
        var service = new StockTransferService(test.Db, test.Movements);

        var (id, error) = await service.RequestAsync(new StockTransferForm
        {
            ToLocationId = test.DestinationId, BranchDepartmentId = test.DestinationDepartmentId,
            Lines = [new StockTransferLineForm { ItemCode = "ITEM-1", Quantity = 1m }]
        }, userId: 1);

        Assert.Equal(0, id);
        Assert.Contains("Available: 0", error);
        Assert.Empty(await test.Db.StockTransfers.ToListAsync());
    }

    [Fact]
    public async Task Transfer_ExecutionRechecksStockAfterAnotherTransfer()
    {
        await using var test = await TestDatabase.CreateAsync();
        await test.SeedStockAsync(20m);
        var service = new StockTransferService(test.Db, test.Movements);

        async Task<long> Request(decimal quantity)
        {
            var (id, error) = await service.RequestAsync(new StockTransferForm
            {
                ToLocationId = test.DestinationId, BranchDepartmentId = test.DestinationDepartmentId,
                Lines = [new StockTransferLineForm { ItemCode = "ITEM-1", Quantity = quantity }]
            }, userId: 1);
            Assert.Null(error);
            Assert.Null(await service.ReviewAsync(id, true, adminId: 2, remarks: null));
            return id;
        }

        var pendingId = await Request(15m);
        var executedId = await Request(10m);
        Assert.Null(await service.ExecuteAsync(executedId, 1, false));
        Assert.Equal(10m, await test.StockAtAsync(test.MainId));

        Assert.Equal("Insufficient Main Location stock.", await service.ExecuteAsync(pendingId, 1, false));
        Assert.Equal(10m, await test.StockAtAsync(test.MainId));
        Assert.Equal(10m, await test.StockAtAsync(test.DestinationId));
        Assert.Equal("Approved", (await test.Db.StockTransfers.SingleAsync(x => x.Id == pendingId)).Status);
        Assert.Equal(2, await test.Db.StockTransactions.CountAsync());
    }

    [Fact]
    public async Task Transfer_MultipleItemsPostOnce_RejectsDuplicateCodes()
    {
        await using var test = await TestDatabase.CreateAsync();
        await test.SeedStockAsync(100m);

        var firstItem = await test.Db.Items.AsNoTracking().SingleAsync();
        var secondItem = new Item
        {
            Code = "ITEM-2",
            EnglishName = "Second item",
            CategoryId = firstItem.CategoryId,
            UnitId = firstItem.UnitId
        };
        test.Db.Items.Add(secondItem);
        await test.Db.SaveChangesAsync();

        test.Db.Stocks.Add(new Stock
        {
            LocationId = test.MainId, ItemId = secondItem.Id, Quantity = 50m, Version = 1
        });
        await test.Db.SaveChangesAsync();

        var service = new StockTransferService(test.Db, test.Movements);
        var duplicate = await service.RequestAsync(new StockTransferForm
        {
            ToLocationId = test.DestinationId, BranchDepartmentId = test.DestinationDepartmentId,
            Lines =
            [
                new() { ItemCode = "ITEM-1", Quantity = 5m },
                new() { ItemCode = "item-1", Quantity = 5m }
            ]
        }, 1);
        Assert.Equal("Each item can be added only once per transfer.", duplicate.Error);
        Assert.Empty(await test.Db.StockTransfers.ToListAsync());

        var tooMuch = await service.RequestAsync(new StockTransferForm
        {
            ToLocationId = test.DestinationId, BranchDepartmentId = test.DestinationDepartmentId,
            Lines =
            [
                new() { ItemCode = "ITEM-1", Quantity = 30m },
                new() { ItemCode = "ITEM-2", Quantity = 51m }
            ]
        }, 1);
        Assert.Equal(0, tooMuch.Id);
        Assert.Contains("ITEM-2", tooMuch.Error);
        Assert.Empty(await test.Db.StockTransfers.ToListAsync());

        var (id, error) = await service.RequestAsync(new StockTransferForm
        {
            ToLocationId = test.DestinationId, BranchDepartmentId = test.DestinationDepartmentId,
            Lines =
            [
                new() { ItemCode = "ITEM-1", Quantity = 30m },
                new() { ItemCode = "ITEM-2", Quantity = 10m }
            ]
        }, 1);

        Assert.Null(error);
        Assert.Equal(2, await test.Db.StockTransferDetails.CountAsync());
        Assert.Null(await service.ReviewAsync(id, true, 2, null));
        Assert.Null(await service.ExecuteAsync(id, 1, false));
        Assert.Null(await service.ExecuteAsync(id, 1, false));

        async Task<decimal> QuantityAt(long locationId, long itemId) =>
            await test.Db.Stocks.AsNoTracking().Where(x =>
                x.LocationId == locationId && x.ItemId == itemId)
                .Select(x => x.Quantity).SingleAsync();

        Assert.Equal(70m, await QuantityAt(test.MainId, test.ItemId));
        Assert.Equal(30m, await QuantityAt(test.DestinationId, test.ItemId));
        Assert.Equal(40m, await QuantityAt(test.MainId, secondItem.Id));
        Assert.Equal(10m, await QuantityAt(test.DestinationId, secondItem.Id));
        Assert.Equal(4, await test.Db.StockTransactions.CountAsync());
    }

    [Fact]
    public async Task DepartmentUser_CannotReadAnotherDepartmentOrBranchStock()
    {
        await using var test = await TestDatabase.CreateAsync();
        var db = test.Db;
        var second = new BranchDepartment
        {
            Department = new Department { Code = "HR", EnglishName = "HR", ArabicName = "HR" },
            LocationId = test.DestinationId
        };
        db.BranchDepartments.Add(second);
        var user = new AppUser { UserName = "dept@example.local", Email = "dept@example.local" };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        db.UserClaims.Add(new IdentityUserClaim<long>
        {
            UserId = user.Id, ClaimType = LocationAccess.DepartmentClaimType,
            ClaimValue = test.DestinationDepartmentId.ToString()
        });
        db.Stocks.AddRange(
            new Stock { LocationId = test.DestinationId, BranchDepartmentId = test.DestinationDepartmentId, ItemId = test.ItemId, Quantity = 10m },
            new Stock { LocationId = test.DestinationId, BranchDepartmentId = second.Id, ItemId = test.ItemId, Quantity = 20m },
            new Stock { LocationId = test.DestinationId, ItemId = test.ItemId, Quantity = 30m },
            new Stock { LocationId = test.MainId, ItemId = test.ItemId, Quantity = 100m });
        await db.SaveChangesAsync();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Role, "DepartmentUser")], "Test"));
        var access = new LocationAccess(db);
        Assert.True(await access.CanAccessScopeAsync(principal, test.DestinationId, test.DestinationDepartmentId));
        Assert.False(await access.CanAccessScopeAsync(principal, test.DestinationId, second.Id));
        Assert.False(await access.CanAccessScopeAsync(principal, test.DestinationId, null));
        Assert.False(await access.CanAccessScopeAsync(principal, test.MainId, test.DestinationDepartmentId));
        var stock = new StockController(db, access)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = principal } }
        };
        var all = Assert.IsType<StockList>(Assert.IsType<ViewResult>(await stock.Index(null, null)).Model);
        Assert.Single(all.Items);
        Assert.Equal(10m, all.Items[0].Quantity);
        Assert.Equal(test.DestinationDepartmentId, Assert.Single(all.DepartmentOptions).Id);
        var forged = Assert.IsType<StockList>(Assert.IsType<ViewResult>(await stock.Index(test.DestinationId, null, branchDepartmentId: second.Id)).Model);
        Assert.Empty(forged.Items);
        var report = await new ReportService(db).GenerateAsync("location", new ReportFilters(),
            [test.DestinationId], null, [test.DestinationDepartmentId]);
        Assert.Single(report.Rows);
        Assert.Equal("10", report.Rows[0][5]);
        var forgedReport = await new ReportService(db).GenerateAsync("location",
            new ReportFilters { BranchDepartmentId = second.Id }, [test.DestinationId], null, [test.DestinationDepartmentId]);
        Assert.Empty(forgedReport.Rows);
        var dashboard = new HomeController(db, access)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = principal } }
        };
        var summary = Assert.IsType<DashboardSummary>(Assert.IsType<ViewResult>(await dashboard.Index()).Model);
        Assert.False(summary.CanUseMainLocation);
        Assert.Equal(1, summary.Cards.Single(x => x.Label == "Assigned branch departments").Value);
        Assert.DoesNotContain(summary.Cards, x => x.Label == "Pending Purchase Orders");
        var adjustments = new StockAdjustmentsController(db, new StockAdjustmentService(db, test.Movements), access, null!)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = principal } }
        };
        Assert.IsType<ForbidResult>(await adjustments.AvailableStock(test.DestinationId, "ITEM-1", second.Id));
        Assert.IsType<ForbidResult>(await adjustments.AvailableStock(test.DestinationId, "ITEM-1"));
        var items = new ItemsController(db, access)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = principal } }
        };
        Assert.IsType<ForbidResult>(await items.Lookup(null, "ITEM-1", test.DestinationId, second.Id));
        Assert.IsType<ForbidResult>(await items.Lookup(null, "ITEM-1", test.DestinationId));
        var transfers = new TransfersController(db, new StockTransferService(db, test.Movements), access)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = principal } }
        };
        var form = Assert.IsType<StockTransferForm>(Assert.IsType<ViewResult>(await transfers.Create()).Model);
        Assert.Single(form.Departments);
        Assert.Equal(test.DestinationDepartmentId, form.Departments[0].Id);
    }

    private sealed class TestDatabase(SqliteConnection connection, AppDbContext db,
        long mainId, long destinationId, long itemId, long supplierId, long destinationDepartmentId) : IAsyncDisposable
    {
        public AppDbContext Db { get; } = db;
        public StockMovementService Movements { get; } = new(db);
        public long MainId { get; } = mainId;
        public long DestinationId { get; } = destinationId;
        public long DestinationDepartmentId { get; } = destinationDepartmentId;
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
            var department = new Department { Code = "IT", EnglishName = "IT", ArabicName = "IT" };
            var mapping = new BranchDepartment { Department = department, LocationId = destination.Id };
            db.BranchDepartments.Add(mapping);
            await db.SaveChangesAsync();
            return new TestDatabase(connection, db, main.Id, destination.Id, item.Id, supplier.Id, mapping.Id);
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
