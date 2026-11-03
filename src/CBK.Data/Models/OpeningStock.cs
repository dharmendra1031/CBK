namespace CBK.Data.Models;

public class OpeningStock
{
    public long Id { get; set; }
    public DateTime EntryDate { get; set; }
    public long MainLocationId { get; set; }
    public Location MainLocation { get; set; } = null!;
    public string? Remarks { get; set; }
    public bool IsPosted { get; set; }
    public DateTime? PostedAt { get; set; }
    public List<OpeningStockDetail> Lines { get; set; } = [];
}
