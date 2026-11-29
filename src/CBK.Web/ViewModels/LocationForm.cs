using System.ComponentModel.DataAnnotations;

namespace CBK.Web.ViewModels;

public class LocationForm
{
    public long Id { get; set; }

    [Required, StringLength(150)]
    public string EnglishName { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string ArabicName { get; set; } = string.Empty;

    public List<long> DepartmentIds { get; set; } = [];

    public bool IsMain { get; set; }
    public bool IsActive { get; set; } = true;
}
