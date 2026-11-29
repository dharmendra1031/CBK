namespace CBK.Data.Models;

public class StockTransfer
{
    public long Id { get; set; }
    public long FromLocationId { get; set; }
    public Location FromLocation { get; set; } = null!;
    public long ToLocationId { get; set; }
    public Location ToLocation { get; set; } = null!;
    public long? BranchDepartmentId { get; set; }
    public BranchDepartment? BranchDepartment { get; set; }
    public long RequestedById { get; set; }
    public DateTime RequestedAt { get; set; }
    public string Status { get; set; } = "Pending Approval";
    public string? Remarks { get; set; }
    public long? ReviewedById { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewRemarks { get; set; }
    public long? ExecutedById { get; set; }
    public DateTime? ExecutedAt { get; set; }
    public List<StockTransferDetail> Lines { get; set; } = [];
}
