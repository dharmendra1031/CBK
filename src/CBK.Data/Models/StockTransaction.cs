namespace CBK.Data.Models;

public class StockTransaction
{
    public long Id { get; set; }
    public long LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public long? BranchDepartmentId { get; set; }
    public BranchDepartment? BranchDepartment { get; set; }
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public string MovementType { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public DateTime PostedAt { get; set; }
    public long SourceId { get; set; }
}
