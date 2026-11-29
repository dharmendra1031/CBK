namespace CBK.Data.Models;

public class Stock
{
    public long Id { get; set; }
    public long LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public long? BranchDepartmentId { get; set; }
    public BranchDepartment? BranchDepartment { get; set; }
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal Quantity { get; set; }
    public long Version { get; set; }
}
