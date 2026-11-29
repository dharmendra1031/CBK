using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CBK.Web.ViewModels;

public sealed class StockAdjustmentForm
{
    [Range(1, long.MaxValue, ErrorMessage = "Select a location.")]
    public long LocationId { get; set; }
    public long? BranchDepartmentId { get; set; }

    [ValidateNever]
    public List<TransferDepartmentOption> Departments { get; set; } = [];

    [Required, StringLength(80)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Remarks { get; set; }

    [MinLength(1, ErrorMessage = "Add at least one item.")]
    public List<StockAdjustmentLineForm> Lines { get; set; } = [];

    [ValidateNever]
    public List<SelectListItem> Locations { get; set; } = [];
}

public sealed class StockAdjustmentLineForm
{
    [Required, StringLength(40)]
    public string ItemCode { get; set; } = string.Empty;

    [Required, Range(typeof(decimal), "0", "999999999999999.999")]
    public decimal? Quantity { get; set; }

    [Required, Range(typeof(decimal), "0", "999999999999999.999")]
    public decimal? SystemQuantity { get; set; }
}

public sealed class StockAdjustmentRow
{
    public long Id { get; set; }
    public DateTime RequestedAt { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}
