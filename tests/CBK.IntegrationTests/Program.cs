using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Oracle.ManagedDataAccess.Client;
using Oracle.EntityFrameworkCore.Infrastructure;

var connection = Environment.GetEnvironmentVariable("CBK_TEST_CONNECTION")
    ?? throw new InvalidOperationException("CBK_TEST_CONNECTION is required.");

var provider = Environment.GetEnvironmentVariable("CBK_TEST_PROVIDER") ?? "SqlServer";
DbContextOptions<AppDbContext> options;
DbContextOptions<AppDbContext> readinessOptions;
if (provider.Equals("Oracle", StringComparison.OrdinalIgnoreCase))
{
    var oracle = new OracleConnectionStringBuilder(connection);
    if (!oracle.UserID.Equals("CBK_INTEGRATION", StringComparison.OrdinalIgnoreCase) ||
        !oracle.DataSource.Equals("127.0.0.1:1521/FREEPDB1", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Oracle integration tests require the isolated local CBK_INTEGRATION schema.");

    options = new DbContextOptionsBuilder<AppDbContext>()
        .UseOracle(connection, oracleOptions => oracleOptions
            .UseOracleSQLCompatibility(OracleSQLCompatibility.DatabaseVersion19)
            .MigrationsAssembly("CBK.Migrations.Oracle"))
        .Options;
    readinessOptions = options;
}
else if (provider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
{
    var builder = new SqlConnectionStringBuilder(connection);
    if (!builder.InitialCatalog.Equals("CBKIntegration", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Integration tests may run only on the CBKIntegration database.");

    options = new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(connection, sql => sql.MigrationsAssembly("CBK.Migrations.SqlServer"))
        .Options;
    builder.InitialCatalog = "master";
    readinessOptions = new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(builder.ConnectionString)
        .Options;
}
else
{
    throw new InvalidOperationException("Unsupported test database provider.");
}

var ready = false;
for (var attempt = 0; attempt < 90; attempt++)
{
    await using var server = new AppDbContext(readinessOptions);
    if (await server.Database.CanConnectAsync())
    {
        ready = true;
        break;
    }
    await Task.Delay(2000);
}
Check(ready, $"Test {provider} was not ready.");

await WithDb(async db =>
{
    Check(db.Database.GetMigrations().Any(), $"No {provider} migrations found.");
    var previous = provider.Equals("Oracle", StringComparison.OrdinalIgnoreCase)
        ? "20261129061827_InitialCreate" : "20261129120000_AddDepartments";
    await db.GetService<IMigrator>().MigrateAsync(previous);
    return true;
});

var (legacyBranchId, legacyDepartmentId) = await WithDb(async db =>
{
    var branch = new Location { EnglishName = "Legacy Branch", ArabicName = "فرع قديم", IsActive = false };
    db.Locations.Add(branch);
    await db.SaveChangesAsync();
    // Seed the old schema before the mapping migration. No department model columns
    // have changed apart from the old required LocationId relationship.
    if (provider.Equals("Oracle", StringComparison.OrdinalIgnoreCase))
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "Departments" ("Code", "EnglishName", "ArabicName", "LocationId", "IsActive")
            VALUES ({"LEGACY"}, {"Legacy Department"}, {"قسم قديم"}, {branch.Id}, 1)
            """);
    else
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO [Departments] ([Code], [EnglishName], [ArabicName], [LocationId], [IsActive])
            VALUES ({"LEGACY"}, {"Legacy Department"}, {"قسم قديم"}, {branch.Id}, 1)
            """);
    var id = await db.Departments.Where(x => x.Code == "LEGACY").Select(x => x.Id).SingleAsync();
    return (branch.Id, id);
});

await WithDb(async db =>
{
    await db.Database.MigrateAsync();
    var department = await db.Departments.AsNoTracking().Include(x => x.BranchDepartments)
        .SingleAsync(x => x.Id == legacyDepartmentId);
    Check(department.Code == "LEGACY" && department.ArabicName == "قسم قديم" && department.IsActive &&
        department.BranchDepartments.Count == 1 &&
        department.BranchDepartments.Single().LocationId == legacyBranchId &&
        department.BranchDepartments.Single().IsActive,
        "Existing department data or original branch assignment was lost during migration.");
    return true;
});
Console.WriteLine($"PASS: {provider} migrations applied; existing department IDs and branch assignments preserved.");

var (mainId, destinationId, itemId, supplierId) = await WithDb(async db =>
{
    var main = new Location { EnglishName = "Main Warehouse", ArabicName = "المستودع الرئيسي", IsMain = true };
    var destination = new Location { EnglishName = "Branch", ArabicName = "Branch" };
    var category = new Category { Code = "TEST", EnglishName = "Test", ArabicName = "Test" };
    var unit = new Unit { Code = "PCS", Name = "Pieces" };
    var supplier = new Supplier { EnglishName = "Supplier", ArabicName = "المورد" };
    db.Locations.AddRange(main, destination);
    db.Categories.Add(category);
    db.Units.Add(unit);
    db.Suppliers.Add(supplier);
    await db.SaveChangesAsync();

    var item = new Item
    {
        Code = "ITEM-001",
        EnglishName = "Test Item",
        CategoryId = category.Id,
        UnitId = unit.Id
    };
    db.Items.Add(item);
    await db.SaveChangesAsync();
    return (main.Id, destination.Id, item.Id, supplier.Id);
});

await WithDb(async db =>
{
    Check(mainId > 0 && destinationId > 0 && itemId > 0 && supplierId > 0 && mainId != destinationId,
        "Database-generated numeric keys are invalid.");
    var main = await db.Locations.AsNoTracking().SingleAsync(x => x.Id == mainId);
    var supplier = await db.Suppliers.AsNoTracking().SingleAsync(x => x.Id == supplierId);
    var item = await db.Items.AsNoTracking().SingleAsync(x => x.Id == itemId);
    Check(main.ArabicName == "المستودع الرئيسي" && supplier.ArabicName == "المورد",
        "Arabic master data did not round-trip.");
    Check(supplier.Email is null && supplier.Mobile is null && item.ArabicName is null && item.BrandId is null,
        "Optional master values did not remain NULL.");
    return true;
});
Console.WriteLine("PASS: Numeric keys, Arabic master data and optional NULL fields.");

var departmentId = await WithDb(async db =>
{
    var it = new Department { Code = "IT", EnglishName = "IT", ArabicName = "تقنية المعلومات",
        BranchDepartments = [new() { LocationId = mainId }, new() { LocationId = destinationId }] };
    db.Departments.AddRange(it,
        new Department { Code = "HR", EnglishName = "HR", ArabicName = "الموارد البشرية",
            BranchDepartments = [new() { LocationId = mainId }] });
    await db.SaveChangesAsync();
    var departments = await db.Departments.AsNoTracking().Include(x => x.BranchDepartments)
        .Where(x => x.BranchDepartments.Any(m => m.LocationId == mainId && m.IsActive)).ToListAsync();
    Check(departments.Count == 2 && departments.All(x => x.Id > 0),
        "Multiple departments must belong to the selected branch.");
    var loaded = departments.Single(x => x.Code == "IT");
    Check(loaded.ArabicName == "تقنية المعلومات" && loaded.BranchDepartments.Count == 2 &&
        loaded.BranchDepartments.Any(m => m.LocationId == destinationId && m.IsActive),
        "Reusable department or Arabic name did not round-trip.");
    return it.Id;
});
await WithDb(async db =>
{
    db.Departments.Add(new Department { Code = "IT", EnglishName = "Duplicate", ArabicName = "مكرر" });
    try
    {
        await db.SaveChangesAsync();
        throw new InvalidOperationException("Duplicate department code was accepted.");
    }
    catch (DbUpdateException) { }
    return true;
});
await WithDb(async db =>
{
    db.BranchDepartments.Add(new BranchDepartment { DepartmentId = departmentId, LocationId = -1 });
    try
    {
        await db.SaveChangesAsync();
        throw new InvalidOperationException("Invalid department branch was accepted.");
    }
    catch (DbUpdateException) { }
    return true;
});
await WithDb(async db =>
{
    db.BranchDepartments.Add(new BranchDepartment { DepartmentId = departmentId, LocationId = mainId });
    try
    {
        await db.SaveChangesAsync();
        throw new InvalidOperationException("Duplicate branch department assignment was accepted.");
    }
    catch (DbUpdateException) { }
    return true;
});
Console.WriteLine("PASS: Reusable departments, multiple branches, Arabic names, unique mappings and foreign keys.");

await WithDb(async db =>
{
    var mappings = await db.BranchDepartments.Where(x => x.DepartmentId == departmentId)
        .OrderBy(x => x.Id).ToListAsync();
    var assigned = mappings.Single(x => x.LocationId == destinationId);
    var otherBranch = mappings.Single(x => x.LocationId == mainId);
    var otherDepartment = await db.BranchDepartments.SingleAsync(x => x.Department.Code == "HR");
    var user = new AppUser { UserName = "department-test", NormalizedUserName = "DEPARTMENT-TEST",
        Email = "department-test@example.invalid", NormalizedEmail = "DEPARTMENT-TEST@EXAMPLE.INVALID" };
    db.Users.Add(user);
    await db.SaveChangesAsync();
    db.UserClaims.Add(new Microsoft.AspNetCore.Identity.IdentityUserClaim<long>
    {
        UserId = user.Id, ClaimType = LocationAccess.DepartmentClaimType,
        ClaimValue = assigned.Id.ToString(System.Globalization.CultureInfo.InvariantCulture)
    });
    await db.SaveChangesAsync();
    var access = new LocationAccess(db);
    Check((await access.AssignedDepartmentIdsAsync(user.Id)).SequenceEqual(new[] { assigned.Id }) &&
        await access.IsDepartmentAssignedAsync(user.Id, assigned.Id) &&
        !await access.IsDepartmentAssignedAsync(user.Id, otherBranch.Id) &&
        !await access.IsDepartmentAssignedAsync(user.Id, otherDepartment.Id) &&
        (await access.AssignedIdsAsync(user.Id)).Length == 0 &&
        !await access.CanReceiveAsync(user.Id),
        "Department assignment granted unrelated department, branch or receiving access.");
    assigned.IsActive = false;
    await db.SaveChangesAsync();
    Check((await access.AssignedDepartmentIdsAsync(user.Id)).Length == 0 &&
        !await access.IsDepartmentAssignedAsync(user.Id, assigned.Id),
        "Inactive branch department retained access.");
    assigned.IsActive = true;
    await db.SaveChangesAsync();
    var department = await db.Departments.SingleAsync(x => x.Id == departmentId);
    department.IsActive = false;
    await db.SaveChangesAsync();
    Check(!await access.IsDepartmentAssignedAsync(user.Id, assigned.Id),
        "Inactive department retained access.");
    department.IsActive = true;
    await db.SaveChangesAsync();
    return true;
});
Console.WriteLine("PASS: Department claims are restricted to one active branch mapping and do not grant branch-wide or receiving access.");


var openingId = await WithDb(async db =>
{
    var service = new OpeningStockService(db, new StockMovementService(db));
    var (id, error) = await service.SaveDraftAsync(new OpeningStockForm
    {
        EntryDate = DateTime.Today,
        Lines = [new OpeningStockLineForm { ItemCode = "ITEM-001", Quantity = 20m }]
    });
    Check(error is null && id > 0, "Opening stock draft failed: " + error);
    return id;
});

await WithDb(async db =>
{
    var service = new OpeningStockService(db, new StockMovementService(db));
    var (posted, error) = await service.PostAsync(openingId);
    Check(posted && error is null, "Opening stock posting failed.");
    return true;
});

await WithDb(async db =>
{
    var (posted, _) = await new OpeningStockService(db, new StockMovementService(db))
        .PostAsync(openingId);
    Check(!posted, "Opening stock posted twice.");
    return true;
});
Console.WriteLine("PASS: Opening stock draft/post is idempotent.");

var orderId = await WithDb(async db =>
{
    var (id, error) = await new PurchaseOrderService(db).CreateAsync(new PurchaseOrderForm
    {
        PoNo = "PO-001",
        PoDate = DateTime.Today,
        SupplierId = supplierId,
        Lines = [new PurchaseOrderLineForm { ItemCode = "ITEM-001", Quantity = 100m }]
    });
    Check(error is null && id > 0, "Purchase order creation failed: " + error);
    return id;
});

await WithDb(async db =>
{
    var (_, error) = await new PurchaseOrderService(db).CreateAsync(new PurchaseOrderForm
    {
        PoNo = "PO-001",
        PoDate = DateTime.Today,
        SupplierId = supplierId,
        Lines = [new PurchaseOrderLineForm { ItemCode = "ITEM-001", Quantity = 1m }]
    });
    Check(error is not null, "Duplicate PO number accepted.");
    return true;
});
Console.WriteLine("PASS: Duplicate PO rejected.");

foreach (var quantity in new[] { 40m, 60m })
{
    var receivingId = await WithDb(async db =>
    {
        var service = new ReceivingService(db, new StockMovementService(db));
        var form = await service.LoadPurchaseOrderAsync("PO-001");
        Check(form is not null && form.Lines.Count == 1, "Purchase order could not be loaded.");
        form.Lines[0].Quantity = quantity;
        var error = await service.CreateDraftAsync(form);
        Check(error is null, "Receiving draft failed: " + error);
        return await db.Receivings.OrderByDescending(x => x.Id).Select(x => x.Id).FirstAsync();
    });

    await WithDb(async db =>
    {
        var service = new ReceivingService(db, new StockMovementService(db));
        var error = await service.PostAsync(receivingId);
        Check(error is null, "Receiving post failed: " + error);
        return true;
    });

    await WithDb(async db =>
    {
        var error = await new ReceivingService(db, new StockMovementService(db)).PostAsync(receivingId);
        Check(error is null, "Receiving retry returned an error.");
        return true;
    });

    await WithDb(async db =>
    {
        var order = await db.PurchaseOrders.SingleAsync(x => x.Id == orderId);
        var remaining = await new ReceivingService(db, new StockMovementService(db))
            .LoadPurchaseOrderAsync("PO-001");
        Check(order.Status == (quantity == 40m ? "Open" : "Closed"), "PO Open/Closed status is incorrect.");
        Check(remaining is not null && remaining.Lines.Single().Remaining == 100m - (quantity == 40m ? 40m : 100m),
            "PO receiving remaining quantity is incorrect.");
        return true;
    });
}

await WithDb(async db =>
{
    var order = await db.PurchaseOrders.SingleAsync(x => x.Id == orderId);
    Check(order.Status == "Closed", "Purchase order status is incorrect.");
    Check(await db.Stocks.AnyAsync(x =>
        x.LocationId == mainId && x.ItemId == itemId && x.Quantity == 120m),
        "Receiving balance is incorrect.");
    return true;
});
Console.WriteLine("PASS: 40+60 partial receiving; retries do not add stock.");

var destinationDepartmentId = await WithDb(db => db.BranchDepartments
    .Where(x => x.DepartmentId == departmentId && x.LocationId == destinationId)
    .Select(x => x.Id).SingleAsync());

var transferId = await WithDb(async db =>
{
    var (id, error) = await new StockTransferService(db, new StockMovementService(db))
        .RequestAsync(new StockTransferForm
        {
            ToLocationId = destinationId, BranchDepartmentId = destinationDepartmentId,
            Lines = [new StockTransferLineForm { ItemCode = "ITEM-001", Quantity = 30m }]
        }, 1);
    Check(error is null && id > 0, "Transfer request failed: " + error);
    return id;
});

await WithDb(async db =>
{
    Check(await db.Stocks.AnyAsync(x => x.LocationId == mainId && x.Quantity == 120m),
        "Transfer request changed stock.");
    var error = await new StockTransferService(db, new StockMovementService(db))
        .ReviewAsync(transferId, true, 1, null);
    Check(error is null, "Transfer approval failed.");
    return true;
});

await WithDb(async db =>
{
    Check(await db.Stocks.AnyAsync(x => x.LocationId == mainId && x.Quantity == 120m),
        "Approval changed stock.");
    var error = await new StockTransferService(db, new StockMovementService(db))
        .ExecuteAsync(transferId, 1, true);
    Check(error is null, "Transfer execution failed: " + error);
    return true;
});

await WithDb(async db =>
{
    var error = await new StockTransferService(db, new StockMovementService(db))
        .ExecuteAsync(transferId, 1, true);
    Check(error is null, "Transfer retry returned an error.");
    return true;
});

await WithDb(async db =>
{
    var mainQty = await db.Stocks.Where(x => x.LocationId == mainId && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync();
    var destinationQty = await db.Stocks.Where(x => x.LocationId == destinationId && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync();
    Check(mainQty == 90m && destinationQty == 30m, "Transfer balances are incorrect.");
    Check(await db.Stocks.AnyAsync(x => x.LocationId == destinationId && x.BranchDepartmentId == destinationDepartmentId && x.ItemId == itemId && x.Quantity == 30m),
        "Destination stock was not scoped to its department.");
    Check(await db.StockTransactions.AnyAsync(x => x.MovementType == "TRANSFER_IN" && x.BranchDepartmentId == destinationDepartmentId && x.Quantity == 30m),
        "Destination ledger lost department scope.");
    Check(await db.StockTransactions.CountAsync() == 5, "Unexpected duplicate ledger movement.");
    return true;
});
Console.WriteLine("PASS: Approval does not post, execution moves stock once.");

await WithDb(async db =>
{
    var service = new StockTransferService(db, new StockMovementService(db));
    var (id, error) = await service.RequestAsync(new StockTransferForm
    {
        ToLocationId = destinationId, BranchDepartmentId = destinationDepartmentId,
        Lines = [new StockTransferLineForm { ItemCode = "ITEM-001", Quantity = 91m }]
    }, 1);
    Check(id == 0 && error is not null && error.Contains("Insufficient"),
        "Oversized transfer request was accepted.");
    Check(await db.StockTransfers.CountAsync() == 1,
        "Rejected transfer request was saved.");
    Check(await db.Stocks.AnyAsync(x => x.LocationId == mainId && x.Quantity == 90m),
        "Insufficient stock rejection modified balances.");
    return true;
});
Console.WriteLine("PASS: Insufficient transfer request rejected before approval.");
await WithDb(async db =>
{
    var service = new ReceivingService(db, new StockMovementService(db));
    var closed = await service.LoadPurchaseOrderAsync("PO-001");
    Check(closed is not null, "Completed PO not found.");
    closed.Lines[0].Quantity = 1m;
    Check(await service.CreateDraftAsync(closed) == "This purchase order is closed.",
        "Closed PO accepted a new receiving draft.");
    return true;
});

var overReceivingId = await WithDb(async db =>
{
    var (_, error) = await new PurchaseOrderService(db).CreateAsync(new PurchaseOrderForm
    {
        PoNo = "PO-OVER",
        PoDate = DateTime.Today,
        SupplierId = supplierId,
        Lines = [new PurchaseOrderLineForm { ItemCode = "ITEM-001", Quantity = 5m }]
    });
    Check(error is null, "Over-receiving test PO could not be created.");

    var service = new ReceivingService(db, new StockMovementService(db));
    var form = await service.LoadPurchaseOrderAsync("PO-OVER");
    Check(form is not null, "Over-receiving test PO could not be loaded.");
    form.Lines[0].Quantity = 6m;
    Check(await service.CreateDraftAsync(form) == "Receiving exceeds the remaining ordered quantity.", "Over-receiving draft was incorrectly accepted.");
    form.Lines[0].Quantity = 5m;
    Check(await service.CreateDraftAsync(form) is null, "Valid receiving draft failed.");
    var id = await db.Receivings.MaxAsync(x => x.Id);
    // Simulate an invalid legacy draft to retain the independent posting guard regression.
    var detail = await db.ReceivingDetails.SingleAsync(x => x.ReceivingId == id);
    detail.Quantity = 6m;
    await db.SaveChangesAsync();
    return id;
});

await WithDb(async db =>
{
    var service = new ReceivingService(db, new StockMovementService(db));
    Check(await service.PostAsync(overReceivingId) ==
        "Receiving exceeds the remaining ordered quantity.", "Over-receiving was incorrectly posted.");
    Check(await db.Stocks.AnyAsync(x => x.LocationId == mainId && x.Quantity == 90m),
        "Over-receiving changed available stock.");
    return true;
});
Console.WriteLine("PASS: Closed PO blocks drafts; over-receiving rejected at draft and posting.");

var (firstTransfer, secondTransfer) = await WithDb(async db =>
{
    var service = new StockTransferService(db, new StockMovementService(db));
    var (first, firstError) = await service.RequestAsync(
        new StockTransferForm { ToLocationId = destinationId, BranchDepartmentId = destinationDepartmentId,
            Lines = [new StockTransferLineForm { ItemCode = "ITEM-001", Quantity = 70m }] }, 1);
    var (second, secondError) = await service.RequestAsync(
        new StockTransferForm { ToLocationId = destinationId, BranchDepartmentId = destinationDepartmentId,
            Lines = [new StockTransferLineForm { ItemCode = "ITEM-001", Quantity = 70m }] }, 1);
    Check(firstError is null && secondError is null, "Concurrent transfer requests failed.");
    Check(await service.ReviewAsync(first, true, 1, null) is null, "First approval failed.");
    Check(await service.ReviewAsync(second, true, 1, null) is null, "Second approval failed.");
    return (first, second);
});

async Task<bool> ExecuteTransfer(long transferId)
{
    try
    {
        return await WithDb(async db =>
            await new StockTransferService(db, new StockMovementService(db))
                .ExecuteAsync(transferId, 1, true) is null);
    }
    catch (DbUpdateException)
    {
        return false;
    }
    catch (SqlException error) when (error.Number is 1205 or 1222)
    {
        return false;
    }
    catch (OracleException error) when (error.Number is 60 or 8177)
    {
        return false;
    }
    catch (InvalidOperationException error)
        when (error.InnerException?.InnerException is SqlException { Number: 1205 or 1222 })
    {
        return false;
    }
}

var executions = await Task.WhenAll(
    ExecuteTransfer(firstTransfer), ExecuteTransfer(secondTransfer));

Check(executions.Count(x => x) == 1,
    "Concurrent transfers must not both spend the same stock.");

await WithDb(async db =>
{
    var mainQty = await db.Stocks.Where(x => x.LocationId == mainId && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync();
    var destinationQty = await db.Stocks.Where(x => x.LocationId == destinationId && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync();
    var completed = await db.StockTransfers.CountAsync(x =>
        (x.Id == firstTransfer || x.Id == secondTransfer) && x.Status == "Transferred");
    Check(mainQty == 20m && destinationQty == 100m && completed == 1,
        "Concurrent transfer totals or status are incorrect.");
    return true;
});
Console.WriteLine("PASS: Concurrent transfers cannot overspend stock.");

await WithDb(async db =>
{
    db.Locations.Add(new Location
    {
        EnglishName = "Invalid duplicate main",
        ArabicName = "Invalid",
        IsMain = true
    });
    try
    {
        await db.SaveChangesAsync();
        throw new InvalidOperationException("Database accepted a second Main Location.");
    }
    catch (DbUpdateException) { }
    return true;
});
Console.WriteLine("PASS: Database prevents duplicate Main Location.");
var directReceivingId = await WithDb(async db =>
{
    var service = new ReceivingService(db, new StockMovementService(db));
    var error = await service.CreateDirectDraftAsync(new DirectReceivingForm
    {
        SupplierId = supplierId,
        ReceivingDate = DateTime.Today,
        Lines = [new DirectReceivingLineForm { ItemCode = "ITEM-001", Quantity = 7m }]
    });
    Check(error is null, "Direct receiving draft failed: " + error);
    var direct = await db.Receivings.OrderByDescending(x => x.Id).FirstAsync();
    Check(direct.PurchaseOrderId is null && direct.SupplierId == supplierId,
        "Direct receiving has incorrect source.");
    return direct.Id;
});

await WithDb(async db =>
{
    var service = new ReceivingService(db, new StockMovementService(db));
    Check(await service.PostAsync(directReceivingId) is null, "Direct receiving post failed.");
    Check(await service.PostAsync(directReceivingId) is null, "Direct receiving retry failed.");
    var quantity = await db.Stocks.Where(x => x.LocationId == mainId && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync();
    Check(quantity == 27m, "Direct receiving did not increase Main stock exactly once.");
    Check(await db.StockTransactions.CountAsync(x => x.MovementType == "RECEIVING") == 3,
        "Direct receiving created duplicate ledger movements.");
    return true;
});
Console.WriteLine("PASS: Direct receiving updates stock once without a PO.");
await WithDb(async db =>
{
    var (_, error) = await new StockAdjustmentService(db, new StockMovementService(db))
        .CreateAsync(new StockAdjustmentForm
        {
            LocationId = mainId,
            Reason = "Physical Count",
            Lines = [new StockAdjustmentLineForm
            {
                ItemCode = "ITEM-001", Quantity = 10m, SystemQuantity = 0m
            }]
        }, 1);
    Check(error?.Contains("System stock changed") == true,
        "Stale counted quantity was accepted at submission.");
    return true;
});

var decreaseId = await WithDb(async db =>
{
    var service = new StockAdjustmentService(db, new StockMovementService(db));
    var (id, error) = await service.CreateAsync(new StockAdjustmentForm
    {
        LocationId = mainId,
        Reason = "Physical Count",
        Lines = [new StockAdjustmentLineForm { ItemCode = "ITEM-001", Quantity = 20m, SystemQuantity = 27m }]
    }, 1);
    Check(error is null && id > 0, "Stock adjustment creation failed: " + error);
    Check(await db.Stocks.Where(x => x.LocationId == mainId && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync() == 27m, "Creating a voucher changed stock.");
    return id;
});

await WithDb(async db =>
{
    var service = new StockAdjustmentService(db, new StockMovementService(db));
    Check(await service.PostAsync(decreaseId, 1) is not null, "Unapproved adjustment posted.");
    Check(await service.ReviewAsync(decreaseId, true, 1, null) is null, "Adjustment approval failed.");
    Check(await db.Stocks.Where(x => x.LocationId == mainId && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync() == 27m, "Approval changed stock.");
    return true;
});

await WithDb(async db =>
{
    var service = new StockAdjustmentService(db, new StockMovementService(db));
    Check(await service.PostAsync(decreaseId, 1) is null, "Decreasing adjustment post failed.");
    Check(await service.PostAsync(decreaseId, 1) is null, "Adjustment retry failed.");
    Check(await db.Stocks.Where(x => x.LocationId == mainId && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync() == 20m, "Decreasing adjustment quantity is incorrect.");
    Check(await db.StockTransactions.CountAsync(x => x.MovementType == "ADJUSTMENT") == 1,
        "Adjustment generated duplicate ledger entries.");
    Check(await db.StockTransactions.AnyAsync(x => x.MovementType == "ADJUSTMENT" && x.Quantity == -7m),
        "Adjustment ledger sign is incorrect.");
    return true;
});
Console.WriteLine("PASS: Adjustment approval does not change stock; posting decreases once.");

var staleId = await WithDb(async db =>
{
    var (id, error) = await new StockAdjustmentService(db, new StockMovementService(db))
        .CreateAsync(new StockAdjustmentForm
        {
            LocationId = mainId,
            Reason = "Physical Count",
            Lines = [new StockAdjustmentLineForm { ItemCode = "ITEM-001", Quantity = 18m, SystemQuantity = 20m }]
        }, 1);
    Check(error is null, "Stale stock voucher creation failed.");
    return id;
});

var extraReceivingId = await WithDb(async db =>
{
    var error = await new ReceivingService(db, new StockMovementService(db))
        .CreateDirectDraftAsync(new DirectReceivingForm
        {
            SupplierId = supplierId,
            ReceivingDate = DateTime.Today,
            Lines = [new DirectReceivingLineForm { ItemCode = "ITEM-001", Quantity = 1m }]
        });
    Check(error is null, "Receiving for stale voucher test failed.");
    return await db.Receivings.MaxAsync(x => x.Id);
});

await WithDb(async db =>
{
    Check(await new ReceivingService(db, new StockMovementService(db)).PostAsync(extraReceivingId) is null,
        "Receiving for stale voucher test could not post.");
    var service = new StockAdjustmentService(db, new StockMovementService(db));
    Check(await service.ReviewAsync(staleId, true, 1, null) is null, "Stale voucher approval failed.");
    Check((await service.PostAsync(staleId, 1))?.Contains("Stock changed") == true,
        "Stale adjustment was allowed to overwrite new stock.");
    Check(await db.Stocks.Where(x => x.LocationId == mainId && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync() == 21m, "Stale adjustment changed stock.");
    return true;
});
Console.WriteLine("PASS: Stale voucher cannot overwrite receiving stock.");

var increaseId = await WithDb(async db =>
{
    var service = new StockAdjustmentService(db, new StockMovementService(db));
    var (id, error) = await service.CreateAsync(new StockAdjustmentForm
    {
        LocationId = mainId,
        Reason = "Physical Count",
        Lines = [new StockAdjustmentLineForm { ItemCode = "ITEM-001", Quantity = 24m, SystemQuantity = 21m }]
    }, 1);
    Check(error is null, "Increasing adjustment creation failed: " + error);
    return id;
});

await WithDb(async db =>
{
    var service = new StockAdjustmentService(db, new StockMovementService(db));
    Check(await service.ReviewAsync(increaseId, true, 1, null) is null, "Increasing adjustment approval failed.");
    Check(await service.PostAsync(increaseId, 1) is null, "Increasing adjustment post failed.");
    Check(await db.Stocks.Where(x => x.LocationId == mainId && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync() == 24m, "Increasing adjustment quantity is incorrect.");
    Check(await db.StockTransactions.CountAsync(x => x.MovementType == "ADJUSTMENT") == 2,
        "Increase or decrease ledger entries missing.");
    return true;
});
Console.WriteLine("PASS: Stock adjustment increase updates balance and ledger.");

await WithDb(async db =>
{
    var service = new StockAdjustmentService(db, new StockMovementService(db));
    var (_, negativeError) = await service.CreateAsync(new StockAdjustmentForm
    {
        LocationId = mainId,
        Reason = "Physical Count",
        Lines = [new StockAdjustmentLineForm
        {
            ItemCode = "ITEM-001", SystemQuantity = 24m, Quantity = -1m
        }]
    }, 1);
    Check(negativeError is not null, "Negative physical count was accepted.");

    var (_, duplicateError) = await service.CreateAsync(new StockAdjustmentForm
    {
        LocationId = mainId,
        Reason = "Physical Count",
        Lines =
        [
            new StockAdjustmentLineForm { ItemCode = "ITEM-001", SystemQuantity = 24m, Quantity = 23m },
            new StockAdjustmentLineForm { ItemCode = "ITEM-001", SystemQuantity = 24m, Quantity = 22m }
        ]
    }, 1);
    Check(duplicateError is not null, "Duplicate item codes were accepted.");
    return true;
});

var rejectedId = await WithDb(async db =>
{
    var service = new StockAdjustmentService(db, new StockMovementService(db));
    var (id, error) = await service.CreateAsync(new StockAdjustmentForm
    {
        LocationId = mainId,
        Reason = "Physical Count",
        Lines = [new StockAdjustmentLineForm { ItemCode = "ITEM-001", SystemQuantity = 24m, Quantity = 22m }]
    }, 1);
    Check(error is null, "Rejected voucher setup failed: " + error);
    Check(await service.ReviewAsync(id, false, 1, "Count not confirmed") is null,
        "Rejecting adjustment failed.");
    Check(await service.PostAsync(id, 1) is not null, "Rejected adjustment was posted.");
    return id;
});

await WithDb(async db =>
{
    var status = await db.StockAdjustments.Where(x => x.Id == rejectedId).Select(x => x.Status).SingleAsync();
    Check(status == "Rejected", "Rejected adjustment status changed.");
    return true;
});

var concurrentId = await WithDb(async db =>
{
    var service = new StockAdjustmentService(db, new StockMovementService(db));
    var (id, error) = await service.CreateAsync(new StockAdjustmentForm
    {
        LocationId = mainId,
        Reason = "Physical Count",
        Lines = [new StockAdjustmentLineForm { ItemCode = "ITEM-001", SystemQuantity = 24m, Quantity = 0m }]
    }, 1);
    Check(error is null, "Concurrent adjustment setup failed: " + error);
    Check(await service.ReviewAsync(id, true, 1, null) is null, "Concurrent adjustment approval failed.");
    return id;
});

async Task PostAdjustmentOnce()
{
    try
    {
        await WithDb(async db =>
        {
            await new StockAdjustmentService(db, new StockMovementService(db)).PostAsync(concurrentId, 1);
            return true;
        });
    }
    catch (DbUpdateException) { }
    catch (SqlException error) when (error.Number is 1205 or 1222) { }
    catch (OracleException error) when (error.Number is 60 or 8177) { }
    catch (InvalidOperationException error)
        when (error.InnerException?.InnerException is SqlException { Number: 1205 or 1222 }) { }
}

await Task.WhenAll(PostAdjustmentOnce(), PostAdjustmentOnce());
await WithDb(async db =>
{
    var service = new StockAdjustmentService(db, new StockMovementService(db));
    Check(await service.PostAsync(concurrentId, 1) is null,
        "Concurrent adjustment could not complete.");
    var quantity = await db.Stocks.Where(x => x.LocationId == mainId && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync();
    var movements = await db.StockTransactions.CountAsync(x => x.MovementType == "ADJUSTMENT");
    Check(quantity == 0m && movements == 3,
        "Concurrent posting duplicated stock changes or ledger entries.");
    return true;
});
Console.WriteLine("PASS: Negative and duplicate lines rejected; rejected and concurrent posting safe.");

await WithDb(async db =>
{
    var report = await new ReportService(db).GenerateAsync(
        "stock", new ReportFilters { LocationId = mainId }, null, null);
    Check(report.Columns.Contains("Adjusted qty"), "Stock report is missing adjustment column.");
    var item = report.Rows.Single(x => x[1] == "ITEM-001");
    Check(item[8] == "-28" && item[9] == "0",
        "Stock report adjustment and current quantities do not reconcile.");
    return true;
});
Console.WriteLine("PASS: Stock report shows net adjustments and current quantity.");

await WithDb(async db =>
{
    var first = await db.BranchDepartments.SingleAsync(x => x.DepartmentId == departmentId && x.LocationId == destinationId);
    var wrong = await db.BranchDepartments.SingleAsync(x => x.DepartmentId == departmentId && x.LocationId == mainId);
    var (bad, error) = await new StockTransferService(db, new StockMovementService(db)).RequestAsync(new StockTransferForm
    {
        ToLocationId = destinationId, BranchDepartmentId = wrong.Id,
        Lines = [new StockTransferLineForm { ItemCode = "ITEM-001", Quantity = 1m }]
    }, 1);
    Check(bad == 0 && error is not null && error.Contains("department"), "Cross-branch mapping was accepted by transfer workflow.");
    var prior = await db.Stocks.Where(x => x.BranchDepartmentId == first.Id && x.ItemId == itemId)
        .Select(x => x.Quantity).SingleAsync();
    var hr = await db.Departments.SingleAsync(x => x.Code == "HR");
    var second = new BranchDepartment { DepartmentId = hr.Id, LocationId = destinationId };
    db.BranchDepartments.Add(second);
    await db.SaveChangesAsync();

    await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
    var movements = new StockMovementService(db);
    await movements.ApplyAsync(destinationId, [new StockChange(itemId, 3m, "TEST_DEPARTMENT", 3)]);
    await movements.ApplyAsync(destinationId, [new StockChange(itemId, 5m, "TEST_DEPARTMENT", 1)], first.Id);
    await movements.ApplyAsync(destinationId, [new StockChange(itemId, 7m, "TEST_DEPARTMENT", 2)], second.Id);
    await db.SaveChangesAsync();
    Check(await db.Stocks.CountAsync(x => x.LocationId == destinationId && x.ItemId == itemId) == 3 &&
        await db.Stocks.AnyAsync(x => x.BranchDepartmentId == first.Id && x.Quantity == prior + 5m) &&
        await db.Stocks.AnyAsync(x => x.BranchDepartmentId == second.Id && x.Quantity == 7m),
        "Department balances were combined with another department or historical branch stock.");
    Check(await db.StockTransactions.CountAsync(x => x.MovementType == "TEST_DEPARTMENT" && x.BranchDepartmentId != null) == 2,
        "Department scope was missing from ledger entries.");
    await transaction.RollbackAsync();
    return true;
});
await WithDb(async db =>
{
    var mapping = await db.BranchDepartments.SingleAsync(x => x.DepartmentId == departmentId && x.LocationId == mainId);
    db.Stocks.Add(new Stock { LocationId = destinationId, BranchDepartmentId = mapping.Id, ItemId = itemId, Quantity = 1m });
    try
    {
        await db.SaveChangesAsync();
        throw new InvalidOperationException("Cross-branch stock mapping was accepted.");
    }
    catch (DbUpdateException) { }
    return true;
});
Console.WriteLine("PASS: Independent department stock and ledger scopes; cross-branch foreign key protection.");

await WithDb(async db =>
{
    var service = new StockTransferService(db, new StockMovementService(db));
    var second = await db.BranchDepartments.SingleAsync(x => x.LocationId == destinationId && x.Department.Code == "HR");
    var first = await db.Stocks.AsNoTracking().SingleAsync(x => x.BranchDepartmentId == destinationDepartmentId && x.ItemId == itemId);
    var opening = new OpeningStockService(db, new StockMovementService(db));
    var (openingId, openingError) = await opening.SaveDraftAsync(new OpeningStockForm
    {
        EntryDate = DateTime.Today,
        Lines = [new OpeningStockLineForm { ItemCode = "ITEM-001", Quantity = 20m }]
    });
    Check(openingError is null && (await opening.PostAsync(openingId)).Posted, "Second department test opening failed.");

    async Task<long> Request(long mapping, decimal quantity)
    {
        var (id, error) = await service.RequestAsync(new StockTransferForm
        {
            ToLocationId = destinationId, BranchDepartmentId = mapping,
            Lines = [new StockTransferLineForm { ItemCode = "ITEM-001", Quantity = quantity }]
        }, 1);
        Check(error is null && id > 0, "Department transfer request failed: " + error);
        Check(await service.ReviewAsync(id, true, 1, null) is null, "Department transfer approval failed.");
        return id;
    }

    var one = await Request(destinationDepartmentId, 8m);
    var two = await Request(second.Id, 12m);
    Check(await db.Stocks.AnyAsync(x => x.LocationId == mainId && x.BranchDepartmentId == null && x.ItemId == itemId && x.Quantity == 20m),
        "Department approvals changed central stock.");
    Check(await service.ExecuteAsync(one, 1, true) is null &&
        await service.ExecuteAsync(two, 1, true) is null &&
        await service.ExecuteAsync(two, 1, true) is null, "Department transfer execution or retry failed.");
    Check(await db.Stocks.AnyAsync(x => x.LocationId == mainId && x.BranchDepartmentId == null && x.ItemId == itemId && x.Quantity == 0m) &&
        await db.Stocks.AnyAsync(x => x.BranchDepartmentId == destinationDepartmentId && x.ItemId == itemId && x.Quantity == first.Quantity + 8m) &&
        await db.Stocks.AnyAsync(x => x.BranchDepartmentId == second.Id && x.ItemId == itemId && x.Quantity == 12m),
        "Actual transfer balances are not independent or conserved.");
    return true;
});
Console.WriteLine("PASS: Actual approved transfers to two departments in one branch conserve stock and prevent duplicate posting.");

await WithDb(async db =>
{
    var first = await db.Stocks.AsNoTracking().SingleAsync(x => x.BranchDepartmentId == destinationDepartmentId && x.ItemId == itemId);
    var second = await db.BranchDepartments.SingleAsync(x => x.LocationId == destinationId && x.Department.Code == "HR");
    var service = new StockAdjustmentService(db, new StockMovementService(db));
    var (id, error) = await service.CreateAsync(new StockAdjustmentForm
    {
        LocationId = destinationId, BranchDepartmentId = second.Id, Reason = "Physical Count",
        Lines = [new StockAdjustmentLineForm { ItemCode = "ITEM-001", SystemQuantity = 12m, Quantity = 9m }]
    }, 1);
    Check(error is null && id > 0, "Department adjustment failed: " + error);
    Check(await service.ReviewAsync(id, true, 1, null) is null, "Department adjustment approval failed.");
    Check(await db.Stocks.AnyAsync(x => x.BranchDepartmentId == second.Id && x.Quantity == 12m),
        "Approval changed department stock.");
    Check(await service.PostAsync(id, 1) is null && await service.PostAsync(id, 1) is null,
        "Department adjustment posting or retry failed.");
    Check(await db.Stocks.AnyAsync(x => x.BranchDepartmentId == second.Id && x.Quantity == 9m) &&
        await db.Stocks.AnyAsync(x => x.BranchDepartmentId == destinationDepartmentId && x.Quantity == first.Quantity) &&
        await db.StockTransactions.CountAsync(x => x.BranchDepartmentId == second.Id && x.MovementType == "ADJUSTMENT" && x.Quantity == -3m) == 1,
        "Adjustment modified another department or duplicated stock posting.");
    var (invalidId, invalidError) = await service.CreateAsync(new StockAdjustmentForm
    {
        LocationId = mainId, BranchDepartmentId = second.Id, Reason = "Physical Count",
        Lines = [new StockAdjustmentLineForm { ItemCode = "ITEM-001", SystemQuantity = 0m, Quantity = 1m }]
    }, 1);
    Check(invalidId == 0 && invalidError is not null, "Wrong branch department adjustment accepted.");
    var reports = new ReportService(db);
    var report = await reports.GenerateAsync("stock", new ReportFilters { BranchDepartmentId = second.Id }, null, null);
    Check(report.Rows.Count == 1 && report.Rows[0][0].Contains(" / HR") && report.Rows[0][8] == "-3" && report.Rows[0][9] == "9",
        "Department stock ledger report does not reconcile.");
    var stock = await reports.GenerateAsync("location", new ReportFilters { BranchDepartmentId = second.Id }, null, null);
    Check(stock.Rows.Count == 1 && stock.Rows[0][5] == "9", "Department stock report scope or quantity incorrect.");
    var transfer = await reports.GenerateAsync("transfer", new ReportFilters { BranchDepartmentId = second.Id }, null, null);
    Check(transfer.Rows.Count == 1 && transfer.Rows[0][3].Contains(" / HR") && transfer.Rows[0][6] == "12",
        "Department transfer report scope or quantity incorrect.");
    foreach (var type in new[] { "stock", "location", "transfer" })
    {
        var own = await reports.GenerateAsync(type, new ReportFilters(), [destinationId], null, [second.Id]);
        var other = await reports.GenerateAsync(type,
            new ReportFilters { BranchDepartmentId = destinationDepartmentId }, [destinationId], null, [second.Id]);
        Check(own.Rows.Count == 1 && other.Rows.Count == 0, "Department report authorization escaped scope: " + type);
    }
    return true;
});
Console.WriteLine("PASS: Department adjustment approval/posting, retry safety, stock and transfer reports reconcile independently.");

Console.WriteLine($"ALL {provider.ToUpperInvariant()} INTEGRATION CHECKS PASSED.");

async Task<T> WithDb<T>(Func<AppDbContext, Task<T>> action)
{
    await using var db = new AppDbContext(options);
    return await action(db);
}

static void Check(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
