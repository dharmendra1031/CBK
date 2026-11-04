using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CBK.Web.ViewModels;

public sealed class ReceivingForm
{
    public long PurchaseOrderId { get; set; }
    public string PoNumber { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    [Required, DataType(DataType.Date)]
    public DateTime? ReceivingDate { get; set; } = DateTime.Today;

    [StringLength(500)]
    public string? Remarks { get; set; }

    public List<ReceivingLineForm> Lines { get; set; } = [];
}

public sealed class ReceivingLineForm
{
    public long PurchaseOrderDetailId { get; set; }
    public string ItemCode { get; set; } = string.Empty;
    public decimal Ordered { get; set; }
    public decimal Received { get; set; }
    public decimal Remaining { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999")]
    public decimal? Quantity { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999")]
    public decimal? Cost { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999")]
    public decimal? Sale { get; set; }
}

public sealed class DirectReceivingForm
{
    [Range(1, long.MaxValue, ErrorMessage = "Select a supplier.")]
    public long SupplierId { get; set; }

    [Required, DataType(DataType.Date)]
    public DateTime? ReceivingDate { get; set; } = DateTime.Today;

    [StringLength(500)]
    public string? Remarks { get; set; }

    [MinLength(1, ErrorMessage = "Add at least one item.")]
    public List<DirectReceivingLineForm> Lines { get; set; } = [];

    [ValidateNever]
    public List<SelectListItem> Suppliers { get; set; } = [];
}

public sealed class DirectReceivingLineForm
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
