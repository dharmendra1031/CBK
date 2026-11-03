namespace CBK.Data.Models;

public class OpeningStockDetail
{
    public long Id { get; set; }
    public long OpeningStockId { get; set; }
    public OpeningStock OpeningStock { get; set; } = null!;
    public long? ItemId { get; set; }
    public Item? Item { get; set; }
    public string? ItemCode { get; set; }
    public string? ItemName { get; set; }
    public decimal? Quantity { get; set; }
    public decimal? Cost { get; set; }
    public decimal? Sale { get; set; }
}
