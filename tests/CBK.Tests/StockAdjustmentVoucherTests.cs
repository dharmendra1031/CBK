using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Xunit;

namespace CBK.Tests;

public class StockAdjustmentVoucherTests
{
    [Fact]
    public async Task SavedVoucherRendersAsPdf()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureCreatedAsync();

        var location = new Location { EnglishName = "Main", ArabicName = "Main", IsMain = true };
        var category = new Category { Code = "CAT", EnglishName = "Category", ArabicName = "Category" };
        var unit = new Unit { Code = "PCS", Name = "Piece" };
        var item = new Item { Code = "ITEM-1", EnglishName = "Sample item", Category = category, Unit = unit };
        var voucher = new StockAdjustment
        {
            Location = location,
            Reason = "Physical Count",
            Status = "Approved",
            RequestedAt = new DateTime(2026, 11, 5, 10, 30, 0, DateTimeKind.Utc),
            Lines = [new StockAdjustmentDetail { Item = item, SystemQuantity = 10m, CountedQuantity = 7m }]
        };
        db.StockAdjustments.Add(voucher);
        await db.SaveChangesAsync();

        var projectRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "../../../../../src/CBK.Web"));
        var pdf = await new StockAdjustmentPrintService(db, new TestEnvironment(projectRoot))
            .RenderPdfAsync(voucher.Id);

        Assert.NotNull(pdf);
        Assert.StartsWith("%PDF", System.Text.Encoding.ASCII.GetString(pdf, 0, 4));
    }

    private sealed class TestEnvironment(string contentRoot) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "CBK.Web";
        public string EnvironmentName { get; set; } = "Development";
        public string ContentRootPath { get; set; } = contentRoot;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = contentRoot;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    }
}
