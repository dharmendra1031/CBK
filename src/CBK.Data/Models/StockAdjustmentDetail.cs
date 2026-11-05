namespace CBK.Data.Models;

public sealed class StockAdjustmentDetail
{
    public long Id { get; set; }
    public long StockAdjustmentId { get; set; }
    public StockAdjustment StockAdjustment { get; set; } = null!;
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal SystemQuantity { get; set; }
    public decimal CountedQuantity { get; set; }
}
