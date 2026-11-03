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
