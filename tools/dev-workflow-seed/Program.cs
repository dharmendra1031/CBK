using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

const string connection = "Server=(localdb)\\MSSQLLocalDB;Database=CBKDev;Trusted_Connection=True;TrustServerCertificate=True";
var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options;
await using var db = new AppDbContext(options);

if (db.Database.GetDbConnection().Database != "CBKDev")
    throw new InvalidOperationException("This seed is limited to CBKDev.");
if (await db.Locations.AnyAsync() || await db.PurchaseOrders.AnyAsync() ||
    await db.Receivings.AnyAsync() || await db.Stocks.AnyAsync() ||
    await db.StockTransactions.AnyAsync())
    throw new InvalidOperationException("Reset business data before running this workflow seed.");

var supplier = await db.Suppliers.OrderBy(x => x.Id).FirstAsync();
var items = await db.Items.OrderBy(x => x.Id).Take(3).ToArrayAsync();
if (items.Length < 3) throw new InvalidOperationException("Seed the public catalog first.");

db.Locations.AddRange(
    new Location { EnglishName = "Main Warehouse", ArabicName = "المستودع الرئيسي", IsMain = true },
    new Location { EnglishName = "Branch", ArabicName = "الفرع" });
await db.SaveChangesAsync();

var poService = new PurchaseOrderService(db);
var (poId, poError) = await poService.CreateAsync(new PurchaseOrderForm
{
    PoNo = "DEV-PO-001",
    PoDate = DateTime.Today,
    SupplierId = supplier.Id,
    Lines = [
        new PurchaseOrderLineForm { ItemCode = items[0].Code, Quantity = 10 },
        new PurchaseOrderLineForm { ItemCode = items[1].Code, Quantity = 6 }
    ]
});
if (poError is not null) throw new InvalidOperationException(poError);

var service = new ReceivingService(db, new StockMovementService(db));
foreach (var quantity in new[] { 4m, 6m })
{
    var form = await service.LoadPurchaseOrderAsync("DEV-PO-001")
        ?? throw new InvalidOperationException("PO lookup failed.");
    form.ReceivingDate = DateTime.Today;
    form.Lines[0].Quantity = quantity;
    form.Lines[1].Quantity = quantity == 4m ? 2m : 4m;
    var draftError = await service.CreateDraftAsync(form);
    if (draftError is not null) throw new InvalidOperationException(draftError);
    var receiptId = await db.Receivings.MaxAsync(x => x.Id);
    var postError = await service.PostAsync(receiptId);
    if (postError is not null) throw new InvalidOperationException(postError);
    if (await service.PostAsync(receiptId) is not null)
        throw new InvalidOperationException("Posting retry failed.");
}

var directError = await service.CreateDirectDraftAsync(new DirectReceivingForm
{
    SupplierId = supplier.Id,
    ReceivingDate = DateTime.Today,
    Lines = [new DirectReceivingLineForm { ItemCode = items[2].Code, Quantity = 3 }]
});
if (directError is not null) throw new InvalidOperationException(directError);
var directId = await db.Receivings.MaxAsync(x => x.Id);
if (await service.PostAsync(directId) is { } directPostError)
    throw new InvalidOperationException(directPostError);

var balances = await db.Stocks.AsNoTracking().ToDictionaryAsync(x => x.ItemId, x => x.Quantity);
if (balances.GetValueOrDefault(items[0].Id) != 10 ||
    balances.GetValueOrDefault(items[1].Id) != 6 ||
    balances.GetValueOrDefault(items[2].Id) != 3 ||
    await db.StockTransactions.CountAsync(x => x.MovementType == "RECEIVING") != 5 ||
    await db.PurchaseOrders.Where(x => x.Id == poId).Select(x => x.Status).SingleAsync() != "Closed")
    throw new InvalidOperationException("Seeded stock, ledger, or PO status does not reconcile.");

Console.WriteLine($"PASS: PO {poId}, two partial receipts, direct receipt, retry safety, 3 stock balances, 5 ledger rows.");
