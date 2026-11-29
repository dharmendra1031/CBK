namespace CBK.Web.ViewModels;

public sealed class ReceivingRow
{
    public long Id { get; init; }
    public DateTime ReceivingDate { get; init; }
    public string PoNumber { get; init; } = string.Empty;
    public string Type { get; init; } = string.Empty;
    public bool IsPosted { get; init; }
}

public sealed class TransferRow
{
    public long Id { get; init; }
    public DateTime RequestedAt { get; init; }
    public string FromLocationName { get; init; } = string.Empty;
    public string ToLocationName { get; init; } = string.Empty;
    public string? DepartmentName { get; init; }
    public string Status { get; init; } = string.Empty;
}
