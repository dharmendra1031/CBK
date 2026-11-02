namespace CBK.Data.Models;

public class Category
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string EnglishName { get; set; } = string.Empty;
    public string ArabicName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
