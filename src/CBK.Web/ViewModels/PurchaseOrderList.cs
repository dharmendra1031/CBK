namespace CBK.Web.ViewModels;

public sealed class PurchaseOrderList
{
    public IReadOnlyList<PurchaseOrderRow> Orders { get; init; } = [];
    public string? Search { get; init; }
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public int TotalCount { get; init; }
}

public sealed class PurchaseOrderRow
{
    public long Id { get; init; }
    public string PoNumber { get; init; } = string.Empty;
    public DateTime PoDate { get; init; }
    public string SupplierName { get; init; } = string.Empty;
    public int LineCount { get; init; }
    public string Status { get; init; } = string.Empty;
    public bool HasDocument { get; init; }
}
