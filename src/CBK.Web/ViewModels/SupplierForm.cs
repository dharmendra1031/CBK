using System.ComponentModel.DataAnnotations;

namespace CBK.Web.ViewModels;

public class SupplierForm
{
    public long Id { get; set; }

    [Required, StringLength(150)]
    public string EnglishName { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string ArabicName { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? Mobile { get; set; }

    [EmailAddress, StringLength(254)]
    public string? Email { get; set; }

    public bool IsActive { get; set; } = true;
}
