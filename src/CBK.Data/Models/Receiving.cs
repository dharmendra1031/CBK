namespace CBK.Data.Models;

public class Receiving
{
    public long Id { get; set; }
    public long? PurchaseOrderId { get; set; }
    public long? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    public DateTime ReceivingDate { get; set; }
    public string? Remarks { get; set; }
    public bool IsPosted { get; set; }
    public DateTime? PostedAt { get; set; }
    public List<ReceivingDetail> Lines { get; set; } = [];
}
