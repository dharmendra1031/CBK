namespace CBK.Data.Models;

public class BranchDepartment
{
    public long Id { get; set; }
    public long DepartmentId { get; set; }
    public Department Department { get; set; } = null!;
    public long LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public bool IsActive { get; set; } = true;
}
