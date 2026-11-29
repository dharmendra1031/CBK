using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Controllers;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CBK.Tests;

public sealed class MainLocationTests
{
    [Fact]
    public async Task CreatingNewMainLocation_DemotesExistingMain()
    {
        await using var database = await TestDatabase.CreateAsync();
        var controller = NewController(database.Context);

        var result = await controller.Create(new LocationForm
        {
            EnglishName = "New Main",
            ArabicName = "الموقع الرئيسي الجديد",
            IsMain = true,
            IsActive = false
        });

        Assert.IsType<RedirectToActionResult>(result);
        var locations = await database.Context.Locations.AsNoTracking().ToListAsync();
        Assert.Single(locations.Where(x => x.IsMain));
        Assert.True(locations.Single(x => x.EnglishName == "New Main").IsActive);
        Assert.False(locations.Single(x => x.EnglishName == "Original Main").IsMain);
        Assert.False(locations.Single(x => x.EnglishName == "Branch").IsMain);
    }

    [Fact]
    public async Task EditingLocationAsMain_DemotesExistingMain()
    {
        await using var database = await TestDatabase.CreateAsync();
        var branch = await database.Context.Locations.SingleAsync(x => x.EnglishName == "Branch");

        var result = await NewController(database.Context).Edit(branch.Id, new LocationForm
        {
            Id = branch.Id,
            EnglishName = branch.EnglishName,
            ArabicName = branch.ArabicName,
            IsMain = true,
            IsActive = false
        });

        Assert.IsType<RedirectToActionResult>(result);
        var locations = await database.Context.Locations.AsNoTracking().ToListAsync();
        Assert.Equal(branch.Id, Assert.Single(locations.Where(x => x.IsMain)).Id);
        Assert.True(locations.Single(x => x.Id == branch.Id).IsActive);
        Assert.False(locations.Single(x => x.EnglishName == "Original Main").IsMain);
    }

    [Fact]
    public async Task EditingMainToNoWithoutReplacement_IsRejected()
    {
        await using var database = await TestDatabase.CreateAsync();
        var main = await database.Context.Locations.SingleAsync(x => x.IsMain);

        var result = await NewController(database.Context).Edit(main.Id, new LocationForm
        {
            Id = main.Id,
            EnglishName = main.EnglishName,
            ArabicName = main.ArabicName,
            IsMain = false
        });

        Assert.IsType<ViewResult>(result);
        Assert.Equal(1, await database.Context.Locations.CountAsync(x => x.IsMain));
    }

    [Fact]
    public async Task LocationDepartmentSelection_DefaultsToActiveAndPreservesMappingIdentity()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var it = new Department { Code = "IT", EnglishName = "IT", ArabicName = "تقنية" };
        var hr = new Department { Code = "HR", EnglishName = "HR", ArabicName = "موارد" };
        var inactive = new Department { Code = "OLD", EnglishName = "Old", ArabicName = "قديم", IsActive = false };
        db.Departments.AddRange(it, hr, inactive);
        await db.SaveChangesAsync();
        var controller = NewController(db);
        var form = Assert.IsType<LocationForm>(Assert.IsType<ViewResult>(await controller.Create()).Model);
        Assert.Equal(new[] { it.Id, hr.Id }.OrderBy(x => x), form.DepartmentIds.OrderBy(x => x));
        form.EnglishName = "New Branch";
        form.ArabicName = "فرع جديد";
        Assert.IsType<RedirectToActionResult>(await controller.Create(form));
        var branch = await db.Locations.SingleAsync(x => x.EnglishName == form.EnglishName);
        var mapping = await db.BranchDepartments.SingleAsync(x => x.LocationId == branch.Id && x.DepartmentId == hr.Id);
        var edit = Assert.IsType<LocationForm>(Assert.IsType<ViewResult>(await controller.Edit(branch.Id)).Model);
        edit.DepartmentIds.Remove(hr.Id);
        Assert.IsType<RedirectToActionResult>(await controller.Edit(branch.Id, edit));
        Assert.False(mapping.IsActive);
        edit.DepartmentIds.Add(hr.Id);
        Assert.IsType<RedirectToActionResult>(await controller.Edit(branch.Id, edit));
        Assert.True(mapping.IsActive);
        Assert.Equal(2, await db.BranchDepartments.CountAsync(x => x.LocationId == branch.Id));
    }

    [Fact]
    public async Task LocationDepartmentSelection_RejectsPendingTransferAndUnknownDepartment()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var branch = await db.Locations.SingleAsync(x => x.EnglishName == "Branch");
        var main = await db.Locations.SingleAsync(x => x.IsMain);
        var department = new Department { Code = "IT", EnglishName = "IT", ArabicName = "تقنية" };
        db.Departments.Add(department);
        await db.SaveChangesAsync();
        var mapping = new BranchDepartment { LocationId = branch.Id, DepartmentId = department.Id };
        db.BranchDepartments.Add(mapping);
        await db.SaveChangesAsync();
        db.StockTransfers.Add(new StockTransfer { FromLocationId = main.Id, ToLocationId = branch.Id,
            BranchDepartmentId = mapping.Id, RequestedById = 1, RequestedAt = DateTime.UtcNow });
        await db.SaveChangesAsync();
        var controller = NewController(db);
        var form = Assert.IsType<LocationForm>(Assert.IsType<ViewResult>(await controller.Edit(branch.Id)).Model);
        form.DepartmentIds.Clear();
        Assert.IsType<ViewResult>(await controller.Edit(branch.Id, form));
        Assert.True(mapping.IsActive);
        controller = NewController(db);
        form.DepartmentIds = [department.Id, long.MaxValue];
        Assert.IsType<ViewResult>(await controller.Edit(branch.Id, form));
        Assert.Equal(1, await db.BranchDepartments.CountAsync());
    }

    [Fact]
    public async Task MainLocationChange_WithOpeningDraft_IsRejected()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var main = await db.Locations.SingleAsync(x => x.IsMain);
        var branch = await db.Locations.SingleAsync(x => !x.IsMain);
        db.OpeningStocks.Add(new OpeningStock { MainLocationId = main.Id, EntryDate = DateTime.Today });
        await db.SaveChangesAsync();
        var controller = NewController(db);
        var form = Assert.IsType<LocationForm>(Assert.IsType<ViewResult>(await controller.Edit(branch.Id)).Model);
        form.IsMain = true;
        Assert.IsType<ViewResult>(await controller.Edit(branch.Id, form));
        Assert.True(main.IsMain);
        Assert.False(branch.IsMain);
        controller = NewController(db);
        Assert.IsType<ViewResult>(await controller.Create(new LocationForm
        {
            EnglishName = "Replacement Main", ArabicName = "موقع بديل", IsMain = true
        }));
        Assert.Equal(2, await db.Locations.CountAsync());
    }

    [Fact]
    public async Task BranchDeactivation_WithLegacyPendingTransfer_IsRejected()
    {
        await using var database = await TestDatabase.CreateAsync();
        var db = database.Context;
        var main = await db.Locations.SingleAsync(x => x.IsMain);
        var branch = await db.Locations.SingleAsync(x => !x.IsMain);
        db.StockTransfers.Add(new StockTransfer
        {
            FromLocationId = main.Id, ToLocationId = branch.Id, RequestedById = 1,
            RequestedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        var controller = NewController(db);
        var form = Assert.IsType<LocationForm>(Assert.IsType<ViewResult>(await controller.Edit(branch.Id)).Model);
        form.IsActive = false;
        Assert.IsType<ViewResult>(await controller.Edit(branch.Id, form));
        Assert.True(branch.IsActive);
    }

    private static LocationsController NewController(AppDbContext db) =>
        new(db)
        {
            TempData = new TempDataDictionary(new DefaultHttpContext(), new EmptyTempDataProvider())
        };

    private sealed class EmptyTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) =>
            new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) { }
    }

    private sealed class TestDatabase(SqliteConnection connection, AppDbContext context) : IAsyncDisposable
    {
        public AppDbContext Context { get; } = context;

        public static async Task<TestDatabase> CreateAsync()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlite(connection).Options;
            var context = new AppDbContext(options);
            await context.Database.EnsureCreatedAsync();
            context.Locations.AddRange(
                new Location { EnglishName = "Original Main", ArabicName = "الموقع الرئيسي", IsMain = true },
                new Location { EnglishName = "Branch", ArabicName = "الفرع" });
            await context.SaveChangesAsync();
            return new TestDatabase(connection, context);
        }

        public async ValueTask DisposeAsync()
        {
            await Context.DisposeAsync();
            await connection.DisposeAsync();
        }
    }
}
