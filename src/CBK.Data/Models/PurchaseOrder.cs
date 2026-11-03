namespace CBK.Data.Models;

public class PurchaseOrder
{
    public long Id { get; set; }
    public string PoNumber { get; set; } = string.Empty;
    public DateTime PoDate { get; set; }
    public long SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public string? Remarks { get; set; }
    public string Status { get; set; } = "Pending";
    public List<PurchaseOrderDetail> Lines { get; set; } = [];
}
