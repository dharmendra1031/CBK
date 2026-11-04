using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CBK.Web.ViewModels;

public sealed class PurchaseOrderForm
{
    [Required, StringLength(50)]
    public string PoNo { get; set; } = string.Empty;

    [Required, DataType(DataType.Date)]
    public DateTime? PoDate { get; set; } = DateTime.Today;

    [Range(1, long.MaxValue, ErrorMessage = "Select a supplier.")]
    public long SupplierId { get; set; }

    [StringLength(500)]
    public string? Remarks { get; set; }

    [MinLength(1, ErrorMessage = "Add at least one item.")]
    public List<PurchaseOrderLineForm> Lines { get; set; } = [];

    [ValidateNever]
    public List<SelectListItem> Suppliers { get; set; } = [];
}

public sealed class PurchaseOrderLineForm
{
    [Required, StringLength(40)]
    public string ItemCode { get; set; } = string.Empty;

    [Required, Range(typeof(decimal), "0.001", "999999999999999.999")]
    public decimal? Quantity { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999")]
    public decimal? Cost { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999")]
    public decimal? Sale { get; set; }
}
