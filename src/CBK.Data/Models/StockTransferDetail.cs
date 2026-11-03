namespace CBK.Data.Models;

public class StockTransferDetail
{
    public long Id { get; set; }
    public long StockTransferId { get; set; }
    public StockTransfer StockTransfer { get; set; } = null!;
    public long ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal Quantity { get; set; }
}
