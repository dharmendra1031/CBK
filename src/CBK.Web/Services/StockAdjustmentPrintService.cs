using System.Globalization;
using CBK.Data.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Reporting.NETCore;

namespace CBK.Web.Services;

public sealed class StockAdjustmentPrintService(AppDbContext db, IWebHostEnvironment environment)
{
    public async Task<byte[]?> RenderPdfAsync(long id)
    {
        var voucher = await db.StockAdjustments.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new
            {
                x.Id, x.Status, x.Reason, x.Remarks, x.ReviewRemarks,
                x.RequestedAt, x.ReviewedAt, x.PostedAt,
                Location = x.BranchDepartment == null ? x.Location.EnglishName : x.Location.EnglishName + " / " + x.BranchDepartment.Department.EnglishName,
                Lines = x.Lines.OrderBy(line => line.Id).Select(line => new
                {
                    Code = line.Item.Code,
                    Description = line.Item.EnglishName,
                    Unit = line.Item.Unit.Code,
                    line.SystemQuantity,
                    line.CountedQuantity
                }).ToList()
            }).SingleOrDefaultAsync();
        if (voucher is null) return null;

        var lines = voucher.Lines.Select((line, index) => new StockAdjustmentVoucherLine
        {
            SNo = index + 1,
            ItemCode = line.Code,
            Description = line.Description,
            Unit = line.Unit,
            SystemQty = line.SystemQuantity,
            CountedQty = line.CountedQuantity,
            Difference = line.CountedQuantity - line.SystemQuantity
        }).ToList();

        using var report = new LocalReport();
        await using var definition = File.OpenRead(Path.Combine(environment.ContentRootPath,
            "Reports", "StockAdjustmentVoucher.rdlc"));
        report.LoadReportDefinition(definition);
        report.DataSources.Add(new ReportDataSource("AdjustmentLines", lines));
        report.SetParameters([
            new("CompanyName", "CBK"),
            new("CompanyNameAr", ""),
            new("VoucherStatus", $"Status: {voucher.Status}"),
            new("ReviewTimeline", $"Reviewed: {FormatDate(voucher.ReviewedAt)}    Posted: {FormatDate(voucher.PostedAt)}"),
            new("ReviewRemarks", $"Review remarks: {voucher.ReviewRemarks ?? ""}"),
            new("DocumentNo", $"SA-{voucher.Id:D6}"),
            new("RequestedAt", FormatDate(voucher.RequestedAt)),
            new("Remarks", voucher.Remarks ?? ""),
            new("Reason", voucher.Reason),
            new("Location", voucher.Location)
        ]);
        return report.Render("PDF");
    }

    private static string FormatDate(DateTime? value) =>
        value?.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture) ?? "";
}

public sealed class StockAdjustmentVoucherLine
{
    public int SNo { get; init; }
    public string ItemCode { get; init; } = "";
    public string Description { get; init; } = "";
    public string Unit { get; init; } = "";
    public decimal SystemQty { get; init; }
    public decimal CountedQty { get; init; }
    public decimal Difference { get; init; }
}
