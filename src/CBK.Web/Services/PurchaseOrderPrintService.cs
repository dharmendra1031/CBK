using System.Globalization;
using CBK.Data.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Reporting.NETCore;

namespace CBK.Web.Services;

public sealed class PurchaseOrderPrintService(AppDbContext db, IWebHostEnvironment environment)
{
    public async Task<byte[]?> RenderPdfAsync(long id)
    {
        var order = await db.PurchaseOrders.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.PoNumber,
                x.PoDate,
                x.Remarks,
                Supplier = x.Supplier.EnglishName,
                Lines = x.Lines.OrderBy(line => line.Id).Select(line => new
                {
                    Code = line.Item.Code,
                    Description = line.Item.EnglishName,
                    Unit = line.Item.Unit.Code,
                    line.Quantity,
                    line.Cost
                }).ToList()
            }).SingleOrDefaultAsync();
        if (order is null) return null;

        var lines = order.Lines.Select((line, index) => new PurchaseVoucherLine
        {
            SNo = index + 1,
            Barcode = line.Code,
            Description = line.Description,
            Unit = line.Unit,
            Qty = line.Quantity,
            UnitPrice = line.Cost,
            TotalAmount = line.Cost.HasValue ? line.Quantity * line.Cost.Value : null
        }).ToList();
        var total = lines.All(x => x.TotalAmount.HasValue)
            ? lines.Sum(x => x.TotalAmount!.Value) : (decimal?)null;
        var mainLocation = await db.Locations.AsNoTracking().Where(x => x.IsMain && x.IsActive)
            .Select(x => x.EnglishName).SingleOrDefaultAsync() ?? "";

        using var report = new LocalReport();
        await using var definition = File.OpenRead(Path.Combine(environment.ContentRootPath,
            "Reports", "PurchaseOrderVoucher.rdlc"));
        report.LoadReportDefinition(definition);
        report.DataSources.Add(new ReportDataSource("PurchaseLines", lines));
        report.SetParameters([
            new ReportParameter("CompanyName", "CBK"),
            new ReportParameter("CompanyNameAr", ""),
            new ReportParameter("Address", ""),
            new ReportParameter("AddressAr", ""),
            new ReportParameter("Phone", ""),
            new ReportParameter("DocumentNo", order.PoNumber),
            new ReportParameter("DocumentDate", order.PoDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture)),
            new ReportParameter("ReferenceNo", order.Remarks ?? ""),
            new ReportParameter("Supplier", order.Supplier),
            new ReportParameter("Store", mainLocation),
            new ReportParameter("Discount", "0"),
            new ReportParameter("NetTotal", total?.ToString(CultureInfo.InvariantCulture) ?? "")
        ]);
        return report.Render("PDF");
    }
}

public sealed class PurchaseVoucherLine
{
    public int SNo { get; init; }
    public string Barcode { get; init; } = "";
    public string Description { get; init; } = "";
    public string Unit { get; init; } = "";
    public decimal Qty { get; init; }
    public decimal? UnitPrice { get; init; }
    public decimal? TotalAmount { get; init; }
}
