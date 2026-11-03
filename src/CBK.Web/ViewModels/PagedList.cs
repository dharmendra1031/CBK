namespace CBK.Web.ViewModels;

public sealed class PagedList<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public string? Search { get; init; }
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public int TotalCount { get; init; }
}
