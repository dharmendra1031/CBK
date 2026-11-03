using CBK.Data.Models;

namespace CBK.Web.ViewModels;

public class ItemIndexModel
{
    public IReadOnlyList<Item> Items { get; set; } = [];
    public string? Search { get; set; }
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public int TotalCount { get; set; }
}
