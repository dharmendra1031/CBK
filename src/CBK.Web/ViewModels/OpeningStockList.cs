namespace CBK.Web.ViewModels;

public sealed class OpeningStockList
{
    public IReadOnlyList<OpeningStockRow> Entries { get; init; } = [];
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public int TotalCount { get; init; }
}

public sealed class OpeningStockRow
{
    public long Id { get; init; }
    public DateTime EntryDate { get; init; }
    public string MainLocationName { get; init; } = string.Empty;
    public int LineCount { get; init; }
    public bool IsPosted { get; init; }
}
