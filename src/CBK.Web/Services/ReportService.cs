using System.Globalization;
using CBK.Data.Data;
using CBK.Web.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public sealed class ReportService(AppDbContext db)
{
    private const int RowLimit = 5000;
    private static readonly CultureInfo Culture = CultureInfo.InvariantCulture;

    public Task<ReportTable> GenerateAsync(string type, ReportFilters filters, long[]? allowedLocations, long? requesterId, long[]? allowedDepartments = null) => type switch
    {
        "stock" => StockAsync(filters, allowedLocations, allowedDepartments),
        "opening" => OpeningAsync(filters),
        "purchase" => PurchaseAsync(filters),
        "receiving" => ReceivingAsync(filters),
        "transfer" => TransferAsync(filters, allowedLocations, requesterId, allowedDepartments),
        "location" => LocationAsync(filters, allowedLocations, allowedDepartments),
        "supplier" => SupplierAsync(filters),
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private async Task<ReportTable> StockAsync(ReportFilters f, long[]? allowed, long[]? departments)
    {
        var query = db.StockTransactions.AsNoTracking().AsQueryable();
        if (allowed is not null) query = query.Where(x => allowed.Contains(x.LocationId));
        if (departments is not null) query = query.Where(x => x.BranchDepartmentId.HasValue && departments.Contains(x.BranchDepartmentId.Value));
        if (f.LocationId is > 0) query = query.Where(x => x.LocationId == f.LocationId);
        if (f.BranchDepartmentId is > 0) query = query.Where(x => x.BranchDepartmentId == f.BranchDepartmentId);
        if (f.CategoryId is > 0) query = query.Where(x => x.Item.CategoryId == f.CategoryId);
        if (f.BrandId is > 0) query = query.Where(x => x.Item.BrandId == f.BrandId);
        if (!string.IsNullOrWhiteSpace(f.ItemCode))
        {
            var code = f.ItemCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.Item.Code == code);
        }
        if (f.AsOfDate.HasValue)
        {
            var before = f.AsOfDate.Value.Date.AddDays(1).AddHours(-3);
            query = query.Where(x => x.PostedAt < before);
        }

        var groups = await query.GroupBy(x => new { x.LocationId, x.ItemId, x.BranchDepartmentId })
            .Select(g => new
            {
                g.Key.LocationId, g.Key.ItemId, g.Key.BranchDepartmentId,
                Opening = g.Sum(x => x.MovementType == "OPENING" ? x.Quantity : 0m),
                Received = g.Sum(x => x.MovementType == "RECEIVING" ? x.Quantity : 0m),
                Transferred = g.Sum(x => x.MovementType == "TRANSFER_OUT" || x.MovementType == "TRANSFER_IN" ? x.Quantity : 0m),
                Adjusted = g.Sum(x => x.MovementType == "ADJUSTMENT" ? x.Quantity : 0m),
                Current = g.Sum(x => x.Quantity)
            })
            .OrderBy(x => x.LocationId).ThenBy(x => x.BranchDepartmentId).ThenBy(x => x.ItemId)
            .Take(RowLimit + 1).ToListAsync();
        var itemIds = groups.Select(x => x.ItemId).Distinct().ToArray();
        var locationIds = groups.Select(x => x.LocationId).Distinct().ToArray();
        var items = await db.Items.AsNoTracking().Where(x => itemIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Code, x.EnglishName, Category = x.Category.EnglishName,
                Brand = x.Brand != null ? x.Brand.EnglishName : "" })
            .ToDictionaryAsync(x => x.Id);
        var locations = await db.Locations.AsNoTracking().Where(x => locationIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.EnglishName);
        var departmentIds = groups.Where(x => x.BranchDepartmentId.HasValue).Select(x => x.BranchDepartmentId!.Value).Distinct().ToArray();
        var departmentNames = await db.BranchDepartments.AsNoTracking().Where(x => departmentIds.Contains(x.Id))
            .Select(x => new { x.Id, Name = x.Department.EnglishName })
            .ToDictionaryAsync(x => x.Id, x => x.Name);
        var rows = groups.Take(RowLimit).Select(x => new[]
        {
            x.BranchDepartmentId.HasValue ? locations[x.LocationId] + " / " + departmentNames[x.BranchDepartmentId.Value] : locations[x.LocationId], items[x.ItemId].Code, items[x.ItemId].EnglishName,
            items[x.ItemId].Category, items[x.ItemId].Brand,
            Qty(x.Opening), Qty(x.Received), Qty(x.Transferred), Qty(x.Adjusted), Qty(x.Current)
        }).ToList();
        return new ReportTable(["Location", "Item code", "Item", "Category", "Brand", "Opening qty", "Received qty", "Transferred qty", "Adjusted qty", "Current qty"], rows, groups.Count > RowLimit);
    }

    private async Task<ReportTable> OpeningAsync(ReportFilters f)
    {
        var query = db.OpeningStockDetails.AsNoTracking().Where(x => x.OpeningStock.IsPosted);
        if (f.FromDate.HasValue) query = query.Where(x => x.OpeningStock.EntryDate >= f.FromDate.Value.Date);
        if (f.ToDate.HasValue) query = query.Where(x => x.OpeningStock.EntryDate < f.ToDate.Value.Date.AddDays(1));
        if (f.CategoryId is > 0) query = query.Where(x => x.Item != null && x.Item.CategoryId == f.CategoryId);
        if (!string.IsNullOrWhiteSpace(f.ItemCode))
        {
            var code = f.ItemCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.ItemCode == code);
        }
        var data = await query.OrderBy(x => x.OpeningStock.EntryDate).ThenBy(x => x.Id)
            .Select(x => new { x.OpeningStockId, x.OpeningStock.EntryDate,
                Location = x.OpeningStock.MainLocation.EnglishName, x.ItemCode, x.ItemName,
                Category = x.Item != null ? x.Item.Category.EnglishName : "", x.Quantity, x.Cost, x.Sale })
            .Take(RowLimit + 1).ToListAsync();
        return Table(["Opening no", "Date", "Location", "Item code", "Item", "Category", "Quantity", "Cost", "Sale"],
            data.Select(x => new[] { x.OpeningStockId.ToString(Culture), Day(x.EntryDate), x.Location,
                x.ItemCode ?? "", x.ItemName ?? "", x.Category, Qty(x.Quantity), Money(x.Cost), Money(x.Sale) }).ToList());
    }

    private async Task<ReportTable> PurchaseAsync(ReportFilters f)
    {
        var query = db.PurchaseOrderDetails.AsNoTracking().AsQueryable();
        if (f.FromDate.HasValue) query = query.Where(x => x.PurchaseOrder.PoDate >= f.FromDate.Value.Date);
        if (f.ToDate.HasValue) query = query.Where(x => x.PurchaseOrder.PoDate < f.ToDate.Value.Date.AddDays(1));
        if (f.SupplierId is > 0) query = query.Where(x => x.PurchaseOrder.SupplierId == f.SupplierId);
        if (!string.IsNullOrWhiteSpace(f.PoNo)) query = query.Where(x => x.PurchaseOrder.PoNumber.Contains(f.PoNo.Trim()));
        if (!string.IsNullOrWhiteSpace(f.Status)) query = query.Where(x => x.PurchaseOrder.Status == f.Status);
        var data = await query.OrderBy(x => x.PurchaseOrder.PoDate).ThenBy(x => x.Id)
            .Select(x => new { x.PurchaseOrder.PoNumber, x.PurchaseOrder.PoDate,
                Supplier = x.PurchaseOrder.Supplier.EnglishName, Code = x.Item.Code,
                Item = x.Item.EnglishName, x.Quantity, x.Cost, x.Sale, x.PurchaseOrder.Status })
            .Take(RowLimit + 1).ToListAsync();
        return Table(["PO No", "PO Date", "Supplier", "Item code", "Item", "Quantity", "Cost", "Sale", "Status"],
            data.Select(x => new[] { x.PoNumber, Day(x.PoDate), x.Supplier, x.Code, x.Item,
                Qty(x.Quantity), Money(x.Cost), Money(x.Sale), x.Status }).ToList());
    }

    private async Task<ReportTable> ReceivingAsync(ReportFilters f)
    {
        var query = db.ReceivingDetails.AsNoTracking().Where(x => x.Receiving.IsPosted);
        if (f.FromDate.HasValue) query = query.Where(x => x.Receiving.ReceivingDate >= f.FromDate.Value.Date);
        if (f.ToDate.HasValue) query = query.Where(x => x.Receiving.ReceivingDate < f.ToDate.Value.Date.AddDays(1));
        if (f.SupplierId is > 0) query = query.Where(x =>
            x.Receiving.SupplierId == f.SupplierId || x.Receiving.PurchaseOrder!.SupplierId == f.SupplierId);
        if (!string.IsNullOrWhiteSpace(f.PoNo)) query = query.Where(x =>
            x.Receiving.PurchaseOrder != null && x.Receiving.PurchaseOrder.PoNumber.Contains(f.PoNo.Trim()));
        if (!string.IsNullOrWhiteSpace(f.ItemCode))
        {
            var code = f.ItemCode.Trim().ToUpperInvariant();
            query = query.Where(x =>
                (x.PurchaseOrderDetail != null && x.PurchaseOrderDetail.Item.Code == code) ||
                (x.Item != null && x.Item.Code == code));
        }

        var data = await query.OrderBy(x => x.Receiving.ReceivingDate).ThenBy(x => x.Id)
            .Select(x => new
            {
                x.ReceivingId,
                x.Receiving.ReceivingDate,
                Type = x.Receiving.PurchaseOrderId.HasValue ? "PO" : "Direct",
                PoNumber = x.Receiving.PurchaseOrder != null ? x.Receiving.PurchaseOrder.PoNumber : "—",
                Supplier = x.Receiving.PurchaseOrder != null
                    ? x.Receiving.PurchaseOrder.Supplier.EnglishName : x.Receiving.Supplier!.EnglishName,
                Code = x.PurchaseOrderDetail != null ? x.PurchaseOrderDetail.Item.Code : x.Item!.Code,
                Item = x.PurchaseOrderDetail != null ? x.PurchaseOrderDetail.Item.EnglishName : x.Item!.EnglishName,
                Ordered = x.PurchaseOrderDetail != null ? (decimal?)x.PurchaseOrderDetail.Quantity : null,
                Received = x.Quantity, x.Cost, x.Sale
            })
            .Take(RowLimit + 1).ToListAsync();

        return Table(["Receiving No", "Date", "Type", "PO No", "Supplier", "Item code", "Item", "Ordered qty", "Received qty", "Cost", "Sale"],
            data.Select(x => new[] { x.ReceivingId.ToString(Culture), Day(x.ReceivingDate), x.Type, x.PoNumber,
                x.Supplier, x.Code, x.Item, x.Ordered.HasValue ? Qty(x.Ordered.Value) : "—",
                Qty(x.Received), Money(x.Cost), Money(x.Sale) }).ToList());
    }

    private async Task<ReportTable> TransferAsync(ReportFilters f, long[]? allowed, long? requesterId, long[]? departments)
    {
        var query = db.StockTransferDetails.AsNoTracking().AsQueryable();
        if (allowed is not null) query = query.Where(x => allowed.Contains(x.StockTransfer.ToLocationId));
        if (departments is not null) query = query.Where(x => x.StockTransfer.BranchDepartmentId.HasValue && departments.Contains(x.StockTransfer.BranchDepartmentId.Value));
        if (requesterId.HasValue) query = query.Where(x => x.StockTransfer.RequestedById == requesterId);
        if (f.FromLocationId is > 0) query = query.Where(x => x.StockTransfer.FromLocationId == f.FromLocationId);
        if (f.ToLocationId is > 0) query = query.Where(x => x.StockTransfer.ToLocationId == f.ToLocationId);
        if (f.BranchDepartmentId is > 0) query = query.Where(x => x.StockTransfer.BranchDepartmentId == f.BranchDepartmentId);
        if (f.TransferNo is > 0) query = query.Where(x => x.StockTransferId == f.TransferNo);
        if (!string.IsNullOrWhiteSpace(f.Status)) query = query.Where(x => x.StockTransfer.Status == f.Status);
        if (!string.IsNullOrWhiteSpace(f.ItemCode))
        {
            var code = f.ItemCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.Item.Code == code);
        }
        if (f.FromDate.HasValue)
        {
            var start = f.FromDate.Value.Date.AddHours(-3);
            query = query.Where(x => x.StockTransfer.RequestedAt >= start);
        }
        if (f.ToDate.HasValue)
        {
            var before = f.ToDate.Value.Date.AddDays(1).AddHours(-3);
            query = query.Where(x => x.StockTransfer.RequestedAt < before);
        }
        var data = await query.OrderBy(x => x.StockTransfer.RequestedAt).ThenBy(x => x.Id)
            .Select(x => new { x.StockTransferId, x.StockTransfer.RequestedAt,
                From = x.StockTransfer.FromLocation.EnglishName, To = x.StockTransfer.BranchDepartment == null ? x.StockTransfer.ToLocation.EnglishName : x.StockTransfer.ToLocation.EnglishName + " / " + x.StockTransfer.BranchDepartment.Department.EnglishName,
                Code = x.Item.Code, Item = x.Item.EnglishName, x.Quantity, x.StockTransfer.Status,
                x.StockTransfer.ReviewedById, x.StockTransfer.ReviewedAt, x.StockTransfer.ExecutedAt })
            .Take(RowLimit + 1).ToListAsync();
        var reviewerIds = data.Where(x => x.ReviewedById.HasValue).Select(x => x.ReviewedById!.Value).Distinct().ToArray();
        var reviewers = await db.Users.AsNoTracking().Where(x => reviewerIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.UserName ?? "");
        return Table(["Transfer No", "Requested", "From", "To", "Item code", "Item", "Quantity", "Status", "Approved by", "Approved date", "Transfer date"],
            data.Select(x => new[] { x.StockTransferId.ToString(Culture), Kuwait(x.RequestedAt), x.From, x.To,
                x.Code, x.Item, Qty(x.Quantity), x.Status,
                x.ReviewedById.HasValue ? reviewers.GetValueOrDefault(x.ReviewedById.Value, "") : "",
                x.ReviewedAt.HasValue ? Kuwait(x.ReviewedAt.Value) : "",
                x.ExecutedAt.HasValue ? Kuwait(x.ExecutedAt.Value) : "" }).ToList());
    }

    private async Task<ReportTable> LocationAsync(ReportFilters f, long[]? allowed, long[]? departments)
    {
        var query = db.Stocks.AsNoTracking().AsQueryable();
        if (allowed is not null) query = query.Where(x => allowed.Contains(x.LocationId));
        if (departments is not null) query = query.Where(x => x.BranchDepartmentId.HasValue && departments.Contains(x.BranchDepartmentId.Value));
        if (f.LocationId is > 0) query = query.Where(x => x.LocationId == f.LocationId);
        if (f.BranchDepartmentId is > 0) query = query.Where(x => x.BranchDepartmentId == f.BranchDepartmentId);
        if (f.CategoryId is > 0) query = query.Where(x => x.Item.CategoryId == f.CategoryId);
        if (!string.IsNullOrWhiteSpace(f.ItemCode))
        {
            var code = f.ItemCode.Trim().ToUpperInvariant();
            query = query.Where(x => x.Item.Code == code);
        }
        var data = await query.OrderBy(x => x.Location.EnglishName).ThenBy(x => x.Item.Code)
            .Select(x => new { Location = x.BranchDepartment == null ? x.Location.EnglishName :
                    x.Location.EnglishName + " / " + x.BranchDepartment.Department.EnglishName, Code = x.Item.Code,
                Item = x.Item.EnglishName, Category = x.Item.Category.EnglishName,
                Unit = x.Item.Unit.Code, x.Quantity })
            .Take(RowLimit + 1).ToListAsync();
        return Table(["Location", "Item code", "Item", "Category", "Unit", "Quantity"],
            data.Select(x => new[] { x.Location, x.Code, x.Item, x.Category, x.Unit, Qty(x.Quantity) }).ToList());
    }

    private async Task<ReportTable> SupplierAsync(ReportFilters f)
    {
        var query = db.PurchaseOrderDetails.AsNoTracking().AsQueryable();
        if (f.SupplierId is > 0) query = query.Where(x => x.PurchaseOrder.SupplierId == f.SupplierId);
        if (f.FromDate.HasValue) query = query.Where(x => x.PurchaseOrder.PoDate >= f.FromDate.Value.Date);
        if (f.ToDate.HasValue) query = query.Where(x => x.PurchaseOrder.PoDate < f.ToDate.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(f.PoNo)) query = query.Where(x => x.PurchaseOrder.PoNumber.Contains(f.PoNo.Trim()));
        var data = await query.GroupBy(x => new { x.PurchaseOrder.SupplierId, x.PurchaseOrder.Supplier.EnglishName })
            .Select(g => new { g.Key.SupplierId, Supplier = g.Key.EnglishName,
                Orders = g.Select(x => x.PurchaseOrderId).Distinct().Count(),
                Quantity = g.Sum(x => x.Quantity),
                KnownCost = g.Sum(x => x.Cost.HasValue ? x.Quantity * x.Cost.Value : 0m),
                MissingCosts = g.Count(x => !x.Cost.HasValue) })
            .OrderBy(x => x.Supplier).Take(RowLimit + 1).ToListAsync();
        return Table(["Supplier code", "Supplier", "Purchase orders", "Ordered qty", "Known cost total"],
            data.Select(x => new[] { x.SupplierId.ToString("D4", Culture), x.Supplier,
                x.Orders.ToString(Culture), Qty(x.Quantity), x.MissingCosts > 0 ? "Incomplete" : Money(x.KnownCost) }).ToList());
    }

    private static ReportTable Table(IReadOnlyList<string> columns, List<string[]> data) =>
        new(columns, data.Take(RowLimit).ToList(), data.Count > RowLimit);
    private static string Day(DateTime value) => value.ToString("yyyy-MM-dd", Culture);
    private static string Kuwait(DateTime value) => value.AddHours(3).ToString("yyyy-MM-dd HH:mm", Culture);
    private static string Qty(decimal? value) => value?.ToString("0.###", Culture) ?? "";
    private static string Money(decimal? value) => value?.ToString("0.000", Culture) ?? "";
}
