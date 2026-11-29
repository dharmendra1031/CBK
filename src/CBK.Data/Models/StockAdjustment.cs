namespace CBK.Data.Models;

public sealed class StockAdjustment
{
    public long Id { get; set; }
    public long LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public long? BranchDepartmentId { get; set; }
    public BranchDepartment? BranchDepartment { get; set; }
    public long RequestedById { get; set; }
    public DateTime RequestedAt { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? Remarks { get; set; }
    public string Status { get; set; } = "Pending Approval";
    public long? ReviewedById { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewRemarks { get; set; }
    public long? PostedById { get; set; }
    public DateTime? PostedAt { get; set; }
    public List<StockAdjustmentDetail> Lines { get; set; } = [];
}
