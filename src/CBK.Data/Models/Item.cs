namespace CBK.Data.Models;

public class Item
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string EnglishName { get; set; } = string.Empty;
    public string? ArabicName { get; set; }
    public long CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public long? BrandId { get; set; }
    public Brand? Brand { get; set; }
    public long UnitId { get; set; }
    public Unit Unit { get; set; } = null!;
    public bool IsActive { get; set; } = true;
}
