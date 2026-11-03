using System.ComponentModel.DataAnnotations;

namespace CBK.Web.ViewModels;

public class CategoryForm
{
    public long Id { get; set; }

    [Required, StringLength(20)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string EnglishName { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string ArabicName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
