using System.ComponentModel.DataAnnotations;

namespace CBK.Web.ViewModels;

public class UnitForm
{
    public long Id { get; set; }

    [Required, StringLength(10)]
    public string Code { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
