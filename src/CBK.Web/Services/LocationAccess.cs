using System.Globalization;
using CBK.Data.Data;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Services;

public sealed class LocationAccess(AppDbContext db)
{
    public const string ClaimType = "CBK.LocationId";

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

    public async Task<bool> CanReceiveAsync(long userId)
    {
        var mainLocationId = await db.Locations.AsNoTracking()
            .Where(x => x.IsMain && x.IsActive)
            .Select(x => x.Id)
            .SingleOrDefaultAsync();

        return mainLocationId != 0 && await IsAssignedAsync(userId, mainLocationId);
    }
}
