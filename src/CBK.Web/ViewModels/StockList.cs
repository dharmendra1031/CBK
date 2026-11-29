using Microsoft.AspNetCore.Mvc.Rendering;

namespace CBK.Web.ViewModels;

public sealed class StockList
{
    public IReadOnlyList<StockRow> Items { get; init; } = [];
    public List<SelectListItem> Locations { get; init; } = [];
    public long? LocationId { get; init; }
    public long? BranchDepartmentId { get; init; }
    public List<SelectListItem> Departments { get; init; } = [];
    public string? Search { get; init; }
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public int TotalCount { get; init; }
}

public sealed class StockRow
{
    public long ItemId { get; init; }
    public string ItemCode { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public string CategoryName { get; init; } = string.Empty;
    public string LocationName { get; init; } = string.Empty;
    public string UnitCode { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
}
