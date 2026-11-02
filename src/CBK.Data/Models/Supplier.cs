namespace CBK.Data.Models;

public class Supplier
{
    public long Id { get; set; }
    public string EnglishName { get; set; } = string.Empty;
    public string ArabicName { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;

    public string Code => Id.ToString("D4");
}
