using System.ComponentModel.DataAnnotations;

namespace CBK.Web.ViewModels;

public sealed class OpeningStockForm
{
    public long Id { get; set; }

    [Required, DataType(DataType.Date)]
    public DateTime? EntryDate { get; set; } = DateTime.Today;

    [StringLength(500)]
    public string? Remarks { get; set; }

    public List<OpeningStockLineForm> Lines { get; set; } = [];
}

public sealed class OpeningStockLineForm
{
    [StringLength(40)]
    public string? ItemCode { get; set; }

    [StringLength(200)]
    public string? ItemName { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999")]
    public decimal? Quantity { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999")]
    public decimal? Cost { get; set; }

    [Range(typeof(decimal), "0", "999999999999999.999")]
    public decimal? Sale { get; set; }
}
