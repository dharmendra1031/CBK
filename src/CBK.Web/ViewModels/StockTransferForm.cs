using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CBK.Web.ViewModels;

public sealed class StockTransferForm
{
    [Range(1, long.MaxValue, ErrorMessage = "Select a destination.")]
    public long ToLocationId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Select an active department in the destination branch.")]
    public long BranchDepartmentId { get; set; }

    [ValidateNever]
    public List<TransferDepartmentOption> Departments { get; set; } = [];

    [StringLength(500)]
    public string? Remarks { get; set; }

    [MinLength(1, ErrorMessage = "Add at least one item.")]
    public List<StockTransferLineForm> Lines { get; set; } = [];

    [ValidateNever]
    public List<SelectListItem> Locations { get; set; } = [];
}

public sealed class StockTransferLineForm
{
    [Required, StringLength(40)]
    public string ItemCode { get; set; } = string.Empty;

    [Required, Range(typeof(decimal), "0.001", "999999999999999.999")]
    public decimal? Quantity { get; set; }
}

public sealed record TransferDepartmentOption(long Id, long LocationId, string Name);
