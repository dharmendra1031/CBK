using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CBK.Web.ViewModels;

public sealed class StockTransferForm
{
    [Range(1, long.MaxValue, ErrorMessage = "Select a destination.")]
    public long ToLocationId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Select an item.")]
    public long ItemId { get; set; }

    [Range(typeof(decimal), "0.001", "999999999999999.999")]
    public decimal Quantity { get; set; }

    [StringLength(500)]
    public string? Remarks { get; set; }

    [ValidateNever]
    public List<SelectListItem> Locations { get; set; } = [];

    [ValidateNever]
    public List<SelectListItem> Items { get; set; } = [];
}
