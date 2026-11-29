using Microsoft.AspNetCore.Mvc.Rendering;

namespace CBK.Web.ViewModels;

public sealed class StockList
{
    public IReadOnlyList<StockRow> Items { get; init; } = [];
    public List<SelectListItem> Locations { get; init; } = [];
    public long? LocationId { get; init; }
    public long? BranchDepartmentId { get; init; }
    public IReadOnlyList<StockDepartmentOption> DepartmentOptions { get; init; } = [];
    public string? Scope { get; init; }
    public string Balance { get; init; } = "available";
    public string? Search { get; init; }
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public int TotalCount { get; init; }
}

public sealed record StockDepartmentOption(long Id, long LocationId, string Name);

public sealed class StockRow
{
    public long LocationId { get; init; }
    public long? BranchDepartmentId { get; init; }
    public long ItemId { get; init; }
    public string ItemCode { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public string CategoryName { get; init; } = string.Empty;
    public string LocationName { get; init; } = string.Empty;
    public string? DepartmentName { get; init; }
    public bool IsMain { get; init; }
    public string UnitCode { get; init; } = string.Empty;
    public decimal Quantity { get; init; }
}
