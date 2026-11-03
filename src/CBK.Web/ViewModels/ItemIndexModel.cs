namespace CBK.Web.ViewModels;

public sealed class ItemIndexModel
{
    public IReadOnlyList<ItemRow> Items { get; init; } = [];
    public string? Search { get; init; }
    public string SearchMode { get; init; } = "code";
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public int TotalCount { get; init; }
}

public sealed class ItemRow
{
    public long Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string EnglishName { get; init; } = string.Empty;
    public string? ArabicName { get; init; }
    public string CategoryName { get; init; } = string.Empty;
    public string? BrandName { get; init; }
    public string UnitCode { get; init; } = string.Empty;
    public bool IsActive { get; init; }
}
