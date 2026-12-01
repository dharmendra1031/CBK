using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public sealed class PurchaseOrderService(AppDbContext db)
{
    public async Task<(long Id, string? Error)> CreateAsync(PurchaseOrderForm form,
        string? documentKey = null, string? documentName = null)
    {
        var poNumber = form.PoNo.Trim();
        var codes = form.Lines.Select(x => x.ItemCode.Trim().ToUpperInvariant()).ToList();

        if (codes.Distinct(StringComparer.Ordinal).Count() != codes.Count)
            return (0, "Each item can be added only once per purchase order.");

        var supplierExists = await db.Suppliers.AnyAsync(x => x.Id == form.SupplierId && x.IsActive);
        if (!supplierExists)
            return (0, "Select an active supplier.");

        if (await db.PurchaseOrders.AnyAsync(x => x.PoNumber == poNumber))
            return (0, "This PO number already exists.");

        var items = await db.Items.AsNoTracking()
            .Where(x => x.IsActive && codes.Contains(x.Code))
            .Select(x => new { x.Id, x.Code })
            .ToDictionaryAsync(x => x.Code, x => x.Id);

        if (items.Count != codes.Count)
            return (0, "One or more items are missing or inactive.");

        var order = new PurchaseOrder
        {
            PoNumber = poNumber,
            PoDate = form.PoDate!.Value.Date,
            Status = "Open",
            SupplierId = form.SupplierId,
            Remarks = form.Remarks?.Trim(),
            DocumentKey = documentKey,
            DocumentName = documentName,
            Lines = form.Lines.Select((line, i) => new PurchaseOrderDetail
            {
                ItemId = items[codes[i]],
                Quantity = line.Quantity!.Value,
                Cost = line.Cost,
                Sale = line.Sale
            }).ToList()
        };

        db.PurchaseOrders.Add(order);
        await db.SaveChangesAsync();
        return (order.Id, null);
    }
}
