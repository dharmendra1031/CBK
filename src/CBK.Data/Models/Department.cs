namespace CBK.Data.Models;

public class Department
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string EnglishName { get; set; } = string.Empty;
    public string ArabicName { get; set; } = string.Empty;
    public long LocationId { get; set; }
    public Location Location { get; set; } = null!;
    public bool IsActive { get; set; } = true;
}
