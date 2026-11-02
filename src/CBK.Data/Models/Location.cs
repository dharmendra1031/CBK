namespace CBK.Data.Models;

public class Location
{
    public long Id { get; set; }
    public string EnglishName { get; set; } = string.Empty;
    public string ArabicName { get; set; } = string.Empty;
    public bool IsMain { get; set; }
    public bool IsActive { get; set; } = true;

    public string Code => $"LOC{Id:D3}";
}
