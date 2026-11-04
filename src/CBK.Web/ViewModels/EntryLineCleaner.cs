namespace CBK.Web.ViewModels;

using Microsoft.AspNetCore.Mvc.ModelBinding;

public static class EntryLineCleaner
{
    public static (string Key, string Message)[] CaptureInputErrors(ModelStateDictionary state) =>
        state.Where(entry => entry.Value?.Errors.Count > 0 &&
            !string.IsNullOrWhiteSpace(entry.Value.AttemptedValue))
            .SelectMany(entry => entry.Value!.Errors.Select(error =>
                (entry.Key, error.ErrorMessage.Length > 0 ? error.ErrorMessage : "Invalid value.")))
            .ToArray();

    public static void RemoveEmpty(PurchaseOrderForm form) => form.Lines.RemoveAll(line =>
        string.IsNullOrWhiteSpace(line.ItemCode) && line.Quantity is null &&
        line.Cost is null && line.Sale is null);

    public static void RemoveEmpty(DirectReceivingForm form) => form.Lines.RemoveAll(line =>
        string.IsNullOrWhiteSpace(line.ItemCode) && line.Quantity is null &&
        line.Cost is null && line.Sale is null);

    public static void RemoveEmpty(StockTransferForm form) => form.Lines.RemoveAll(line =>
        string.IsNullOrWhiteSpace(line.ItemCode) && line.Quantity is null);

    public static void RemoveEmpty(OpeningStockForm form) => form.Lines.RemoveAll(line =>
        string.IsNullOrWhiteSpace(line.ItemCode) && string.IsNullOrWhiteSpace(line.ItemName) &&
        line.Quantity is null && line.Cost is null && line.Sale is null);
}
