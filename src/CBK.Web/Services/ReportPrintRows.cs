namespace CBK.Web.Services;

// These dataset shapes match the committed RDLC fields exactly.
public sealed record StockPrintRow(string Location, string ItemCode, string Item, string Category,
    string Brand, string OpeningQty, string ReceivedQty, string TransferredQty, string AdjustedQty, string CurrentQty);

public sealed record OpeningPrintRow(string OpeningNo, string Date, string Location, string ItemCode,
    string Item, string Category, string Quantity, string Cost, string Sale);

public sealed record PurchasePrintRow(string PoNo, string PoDate, string Supplier, string ItemCode,
    string Item, string Quantity, string Cost, string Sale, string Status);

public sealed record ReceivingPrintRow(string ReceivingNo, string Date, string Type, string PoNo,
    string Supplier, string ItemCode, string Item, string OrderedQty, string ReceivedQty,
    string Cost, string Sale);

public sealed record TransferPrintRow(string TransferNo, string Requested, string FromLocation,
    string ToLocation, string ItemCode, string Item, string Quantity, string Status,
    string ApprovedBy, string ApprovedDate, string TransferDate);

public sealed record LocationPrintRow(string Location, string ItemCode, string Item,
    string Category, string Unit, string Quantity);

public sealed record SupplierPrintRow(string SupplierCode, string Supplier,
    string PurchaseOrders, string OrderedQty, string KnownCostTotal);
