namespace CBK.Data.Models;

public class PurchaseOrder
{
    public long Id { get; set; }
    public string PoNumber { get; set; } = string.Empty;
    public DateTime PoDate { get; set; }
    public long SupplierId { get; set; }
    public Supplier Supplier { get; set; } = null!;
    public string? Remarks { get; set; }
    public string? DocumentKey { get; set; }
    public string? DocumentName { get; set; }
    public string Status { get; set; } = "Open";
    public List<PurchaseOrderDetail> Lines { get; set; } = [];
}
