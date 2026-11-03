using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CBK.Web.ViewModels;

public class ItemForm
{
    public long Id { get; set; }

    [Required, StringLength(40)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string EnglishName { get; set; } = string.Empty;

    [StringLength(200)]
    public string? ArabicName { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Select a category.")]
    public long CategoryId { get; set; }

    public long? BrandId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Select a unit.")]
    public long UnitId { get; set; }

    public bool IsActive { get; set; } = true;

    [ValidateNever]
    public List<SelectListItem> Categories { get; set; } = [];

    [ValidateNever]
    public List<SelectListItem> Brands { get; set; } = [];

    [ValidateNever]
    public List<SelectListItem> Units { get; set; } = [];
}
