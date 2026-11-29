using System.Collections;
using CBK.Web.ViewModels;
using Microsoft.Reporting.NETCore;

namespace CBK.Web.Services;

public sealed class ReportPdfService(IWebHostEnvironment environment)
{
    public byte[] Render(string type, string language, ReportTable table, ReportFilters filters)
    {
        var rows = Dataset(type, table.Rows);
        var template = Path.Combine(environment.ContentRootPath, "Reports", $"{type}-{language}.rdlc");
        using var report = new LocalReport();
        using var definition = File.OpenRead(template);
        report.LoadReportDefinition(definition);
        report.DataSources.Add(new ReportDataSource("ReportRows", rows));
        var summary = new List<string>();
        if (filters.FromDate.HasValue) summary.Add($"From: {filters.FromDate:yyyy-MM-dd}");
        if (filters.ToDate.HasValue) summary.Add($"To: {filters.ToDate:yyyy-MM-dd}");
        if (filters.AsOfDate.HasValue) summary.Add($"As of: {filters.AsOfDate:yyyy-MM-dd}");
        if (filters.SupplierId.HasValue) summary.Add($"Supplier ID: {filters.SupplierId}");
        if (filters.LocationId.HasValue) summary.Add($"Location ID: {filters.LocationId}");
        if (filters.BranchDepartmentId.HasValue) summary.Add($"Branch department ID: {filters.BranchDepartmentId}");
        if (!string.IsNullOrWhiteSpace(filters.ItemCode)) summary.Add($"Item: {filters.ItemCode.Trim()}");
        if (!string.IsNullOrWhiteSpace(filters.PoNo)) summary.Add($"PO: {filters.PoNo.Trim()}");
        if (table.Truncated) summary.Add("First 5,000 rows shown");
        report.SetParameters(new ReportParameter("FilterSummary", summary.Count == 0 ? "All records" : string.Join("    ", summary)));
        return report.Render("PDF");
    }

    private static IEnumerable Dataset(string type, IReadOnlyList<string[]> rows) => type switch
    {
        "stock" => rows.Select(r => new StockPrintRow(r[0], r[1], r[2], r[3], r[4], r[5], r[6], r[7], r[8], r[9])).ToList(),
        "opening" => rows.Select(r => new OpeningPrintRow(r[0], r[1], r[2], r[3], r[4], r[5], r[6], r[7], r[8])).ToList(),
        "purchase" => rows.Select(r => new PurchasePrintRow(r[0], r[1], r[2], r[3], r[4], r[5], r[6], r[7], r[8])).ToList(),
        "receiving" => rows.Select(r => new ReceivingPrintRow(r[0], r[1], r[2], r[3], r[4], r[5], r[6], r[7], r[8], r[9], r[10])).ToList(),
        "transfer" => rows.Select(r => new TransferPrintRow(r[0], r[1], r[2], r[3], r[4], r[5], r[6], r[7], r[8], r[9], r[10])).ToList(),
        "location" => rows.Select(r => new LocationPrintRow(r[0], r[1], r[2], r[3], r[4], r[5])).ToList(),
        "supplier" => rows.Select(r => new SupplierPrintRow(r[0], r[1], r[2], r[3], r[4])).ToList(),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
