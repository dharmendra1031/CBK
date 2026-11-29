using Microsoft.AspNetCore.Mvc.Rendering;

namespace CBK.Web.ViewModels;

public sealed class ReportFilters
{
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public DateTime? AsOfDate { get; set; }
    public long? LocationId { get; set; }
    public long? BranchDepartmentId { get; set; }
    public long? FromLocationId { get; set; }
    public long? ToLocationId { get; set; }
    public long? SupplierId { get; set; }
    public long? CategoryId { get; set; }
    public long? BrandId { get; set; }
    public string? ItemCode { get; set; }
    public string? PoNo { get; set; }
    public string? Status { get; set; }
    public long? TransferNo { get; set; }
}

public sealed class ReportDetailModel
{
    public required string Type { get; init; }
    public required string Title { get; init; }
    public required ReportFilters Filters { get; init; }
    public required IReadOnlyList<SelectListItem> Locations { get; init; }
    public IReadOnlyList<SelectListItem> Departments { get; init; } = [];
    public required IReadOnlyList<SelectListItem> SourceLocations { get; init; }
    public required IReadOnlyList<SelectListItem> Suppliers { get; init; }
    public required IReadOnlyList<SelectListItem> Categories { get; init; }
    public required IReadOnlyList<SelectListItem> Brands { get; init; }
    public ReportTable? Table { get; init; }
    public string? Error { get; init; }
}

public sealed record ReportTable(IReadOnlyList<string> Columns, IReadOnlyList<string[]> Rows, bool Truncated = false);
