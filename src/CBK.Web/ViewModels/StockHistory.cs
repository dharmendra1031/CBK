namespace CBK.Web.ViewModels;

public sealed class StockHistory
{
    public long ItemId { get; init; }
    public long LocationId { get; init; }
    public long? BranchDepartmentId { get; init; }
    public string ItemCode { get; init; } = string.Empty;
    public string ItemName { get; init; } = string.Empty;
    public string UnitCode { get; init; } = string.Empty;
    public string LocationName { get; init; } = string.Empty;
    public string? DepartmentName { get; init; }
    public bool IsMain { get; init; }
    public decimal Balance { get; init; }
    public IReadOnlyList<StockHistoryRow> Rows { get; init; } = [];
    public int Page { get; init; }
    public int TotalPages { get; init; }
}

public sealed record StockHistoryRow(long Id, DateTime PostedAt, string MovementType, decimal Quantity,
    long SourceId, long? VoucherId, string Controller);
