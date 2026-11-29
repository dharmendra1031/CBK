using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Controllers;
using CBK.Web.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CBK.Tests;

public sealed class ListingQueryTests
{
    [Fact]
    public async Task ItemSearchModesAndStockOrder_PreserveExpectedResults()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var location = new Location
        {
            EnglishName = "Main", ArabicName = "Main", IsMain = true
        };
        var category = new Category
        {
            Code = "CAT", EnglishName = "Tools", ArabicName = "Tools"
        };
        var unit = new Unit { Code = "PCS", Name = "Pieces" };
        var hammer = new Item
        {
            Code = "TOOL-200", EnglishName = "Hammer", Category = category, Unit = unit
        };
        var saw = new Item
        {
            Code = "N-100", EnglishName = "Saw", Category = category, Unit = unit
        };
        var secondary = new Location
        {
            EnglishName = "Secondary", ArabicName = "Secondary", IsActive = true
        };

        location.IsActive = true;
        db.AddRange(location, secondary, hammer, saw);
        await db.SaveChangesAsync();

        var items = new ItemsController(db, new LocationAccess(db))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.Role, "Admin")], "Test"))
                }
            }
        };

        var fastResult = Assert.IsType<ViewResult>(await items.Index("TOOL", 1, "code"));
        var fast = Assert.IsType<ItemIndexModel>(fastResult.Model);
        Assert.Equal("code", fast.SearchMode);
        Assert.Equal("TOOL-200", Assert.Single(fast.Items).Code);

        var anywhereResult = Assert.IsType<ViewResult>(await items.Index("amm", 1, "anywhere"));
        var anywhere = Assert.IsType<ItemIndexModel>(anywhereResult.Model);
        Assert.Equal("anywhere", anywhere.SearchMode);
        Assert.Equal("TOOL-200", Assert.Single(anywhere.Items).Code);

        var lookupResult = Assert.IsType<JsonResult>(await items.Lookup("missing", "TOOL-200"));
        var lookupJson = System.Text.Json.JsonSerializer.Serialize(lookupResult.Value);
        Assert.Contains("TOOL-200", lookupJson);
        Assert.Contains("Hammer", lookupJson);
        Assert.Contains("PCS", lookupJson);
        Assert.DoesNotContain("N-100", lookupJson);

        db.Stocks.AddRange(
            new Stock { LocationId = location.Id, ItemId = hammer.Id, Quantity = 10m },
            new Stock { LocationId = location.Id, ItemId = saw.Id, Quantity = 20m },
            new Stock { LocationId = secondary.Id, ItemId = hammer.Id, Quantity = 4m });
        await db.SaveChangesAsync();

        var mainLookup = Assert.IsType<JsonResult>(await items.Lookup(null, "TOOL-200"));
        var mainJson = System.Text.Json.JsonSerializer.Serialize(mainLookup.Value);
        Assert.Contains("\"AvailableStock\":10", mainJson);

        var secondaryLookup = Assert.IsType<JsonResult>(await items.Lookup(null, "TOOL-200", secondary.Id));
        var secondaryJson = System.Text.Json.JsonSerializer.Serialize(secondaryLookup.Value);
        Assert.Contains("\"AvailableStock\":4", secondaryJson);

        items.ControllerContext.HttpContext.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.Role, "LocationManager"),
             new Claim(ClaimTypes.NameIdentifier, "987")], "Test"));
        Assert.IsType<ForbidResult>(await items.Lookup(null, "TOOL-200", secondary.Id));

        var stockController = new StockController(db, new LocationAccess(db))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.Role, "Admin")], "Test"))
                }
            }
        };
        var stockResult = Assert.IsType<ViewResult>(
            await stockController.Index(location.Id, null, 1));
        var stock = Assert.IsType<StockList>(stockResult.Model);
        Assert.Equal(new[] { hammer.Id, saw.Id }, stock.Items.Select(x => x.ItemId));
        var central = Assert.IsType<StockList>(Assert.IsType<ViewResult>(
            await stockController.Index(null, null, scope: "central")).Model);
        Assert.Equal(2, central.Items.Count);
        Assert.All(central.Items, row => Assert.True(row.IsMain));
        var branch = Assert.IsType<StockList>(Assert.IsType<ViewResult>(
            await stockController.Index(null, null, scope: "branch")).Model);
        Assert.Equal(4m, Assert.Single(branch.Items).Quantity);
        db.Stocks.Add(new Stock { LocationId = secondary.Id, ItemId = saw.Id, Quantity = 0m });
        await db.SaveChangesAsync();
        var zero = Assert.IsType<StockList>(Assert.IsType<ViewResult>(
            await stockController.Index(null, null, balance: "zero")).Model);
        Assert.Equal(saw.Id, Assert.Single(zero.Items).ItemId);
    }
}
