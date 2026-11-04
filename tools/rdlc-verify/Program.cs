using CBK.Data.Data;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

var repoRoot = Path.GetFullPath("../..", Directory.GetCurrentDirectory());
var webRoot = Path.Combine(repoRoot, "src", "CBK.Web");
var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = webRoot });
var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=CBKDev;Trusted_Connection=True;TrustServerCertificate=True")
    .Options;
await using var db = new AppDbContext(options);
var id = await db.PurchaseOrders.Select(x => x.Id).FirstAsync();
var pdf = await new PurchaseOrderPrintService(db, builder.Environment).RenderPdfAsync(id)
    ?? throw new InvalidOperationException("PO missing.");
var output = Path.Combine(repoRoot, "tmp", "pdfs");
Directory.CreateDirectory(output);
await File.WriteAllBytesAsync(Path.Combine(output, "purchase-order-sample.pdf"), pdf);
Console.WriteLine($"Rendered {pdf.Length} bytes for PO {id}.");
var reports = new ReportService(db);
var printer = new ReportPdfService(builder.Environment);
foreach (var type in new[] { "stock", "opening", "purchase", "receiving", "transfer", "location", "supplier" })
{
    var table = await reports.GenerateAsync(type, new ReportFilters(), null, null);
    foreach (var language in new[] { "en", "ar" })
    {
        var bytes = printer.Render(type, language, table, new ReportFilters());
        if (bytes.Length < 100 || bytes[0] != '%' || bytes[1] != 'P')
            throw new InvalidOperationException($"Invalid {type}-{language} PDF.");
        await File.WriteAllBytesAsync(Path.Combine(output, $"{type}-{language}.pdf"), bytes);
        Console.WriteLine($"Rendered {type}-{language}: {table.Rows.Count} rows, {bytes.Length} bytes.");
    }
}
