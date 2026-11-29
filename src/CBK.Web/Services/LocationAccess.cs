using System.Globalization;
using System.Security.Claims;
using CBK.Data.Data;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public sealed class LocationAccess(AppDbContext db)
{
    public const string ClaimType = "CBK.LocationId";
    public const string DepartmentClaimType = "CBK.BranchDepartmentId";

    public async Task<long[]> AssignedIdsAsync(long userId)
    {
        var values = await db.UserClaims.AsNoTracking()
            .Where(x => x.UserId == userId && x.ClaimType == ClaimType)
            .Select(x => x.ClaimValue)
            .ToListAsync();

        return values
            .Where(x => long.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            .Select(x => long.Parse(x!, CultureInfo.InvariantCulture))
            .Distinct()
            .ToArray();
    }

    public Task<bool> IsAssignedAsync(long userId, long locationId) =>
        db.UserClaims.AnyAsync(x => x.UserId == userId &&
            x.ClaimType == ClaimType &&
            x.ClaimValue == locationId.ToString(CultureInfo.InvariantCulture));

    public async Task<long[]> AssignedDepartmentIdsAsync(long userId)
    {
        var values = await db.UserClaims.AsNoTracking()
            .Where(x => x.UserId == userId && x.ClaimType == DepartmentClaimType)
            .Select(x => x.ClaimValue).ToListAsync();

        var ids = values
            .Where(x => long.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            .Select(x => long.Parse(x!, CultureInfo.InvariantCulture))
            .Distinct().ToArray();

        if (ids.Length == 0) return [];
        return await db.BranchDepartments.AsNoTracking()
            .Where(x => ids.Contains(x.Id) && x.IsActive &&
                x.Department.IsActive && x.Location.IsActive)
            .Select(x => x.Id).ToArrayAsync();
    }

    public async Task<bool> IsDepartmentAssignedAsync(long userId, long branchDepartmentId)
    {
        var value = branchDepartmentId.ToString(CultureInfo.InvariantCulture);
        return await db.UserClaims.AnyAsync(x => x.UserId == userId &&
            x.ClaimType == DepartmentClaimType && x.ClaimValue == value) &&
            await db.BranchDepartments.AnyAsync(x => x.Id == branchDepartmentId && x.IsActive &&
                x.Department.IsActive && x.Location.IsActive);
    }

    // Branch IDs derived from department assignments are for lookup/display, not branch-level authorization.
    public Task<long[]> BranchIdsForDepartmentsAsync(long[] departmentIds) =>
        db.BranchDepartments.AsNoTracking().Where(x => departmentIds.Contains(x.Id))
            .Select(x => x.LocationId).Distinct().ToArrayAsync();

    public async Task<bool> CanAccessScopeAsync(ClaimsPrincipal user, long locationId, long? departmentId)
    {
        if (user.IsInRole("Admin")) return true;
        if (!long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return false;
        if (user.IsInRole("DepartmentUser"))
            return departmentId.HasValue && await IsDepartmentAssignedAsync(userId, departmentId.Value) &&
                await db.BranchDepartments.AnyAsync(x => x.Id == departmentId && x.LocationId == locationId);
        return user.IsInRole("LocationManager") && await IsAssignedAsync(userId, locationId);
    }

    public async Task<bool> CanReceiveAsync(long userId)
    {
        var mainLocationId = await db.Locations.AsNoTracking()
            .Where(x => x.IsMain && x.IsActive)
            .Select(x => x.Id)
            .SingleOrDefaultAsync();

        return mainLocationId != 0 && await IsAssignedAsync(userId, mainLocationId);
    }
}
