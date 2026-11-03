namespace CBK.Data.Models;

public class PurchaseOrderDetail
{
    public long Id { get; set; }
    public long PurchaseOrderId { get; set; }
    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal? Cost { get; set; }
    public decimal? Sale { get; set; }
}
