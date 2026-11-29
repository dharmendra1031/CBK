using CBK.Data.Data;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public static class DepartmentMappingGuard
{
    public const string Error = "A department with stock or pending or approved inventory requests cannot be disabled.";

    public static async Task<bool> HasOpenInventoryAsync(AppDbContext db, long[] mappingIds)
    {
        if (mappingIds.Length == 0) return false;
        return await db.Stocks.AnyAsync(x => x.BranchDepartmentId.HasValue &&
                   mappingIds.Contains(x.BranchDepartmentId.Value) && x.Quantity != 0)
            || await db.StockTransfers.AnyAsync(x => x.BranchDepartmentId.HasValue &&
                   mappingIds.Contains(x.BranchDepartmentId.Value) &&
                   (x.Status == "Pending Approval" || x.Status == "Approved"))
            || await db.StockAdjustments.AnyAsync(x => x.BranchDepartmentId.HasValue &&
                   mappingIds.Contains(x.BranchDepartmentId.Value) &&
                   (x.Status == "Pending Approval" || x.Status == "Approved"));
    }
}
