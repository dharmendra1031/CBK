namespace CBK.Data.Models;

public class ReceivingDetail
{
    public long Id { get; set; }
    public long ReceivingId { get; set; }
    public Receiving Receiving { get; set; } = null!;
    public long PurchaseOrderDetailId { get; set; }
    public PurchaseOrderDetail PurchaseOrderDetail { get; set; } = null!;
    public decimal Quantity { get; set; }
    public decimal? Cost { get; set; }
    public decimal? Sale { get; set; }
}
