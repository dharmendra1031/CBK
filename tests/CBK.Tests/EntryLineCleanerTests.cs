using CBK.Web.ViewModels;
using System.ComponentModel.DataAnnotations;
using Xunit;

namespace CBK.Tests;

public class EntryLineCleanerTests
{
    [Fact]
    public void StarterRowsHaveBlankQuantityAndFilledRowsRequireIt()
    {
        Assert.Null(new PurchaseOrderLineForm().Quantity);
        Assert.Null(new DirectReceivingLineForm().Quantity);
        Assert.Null(new StockTransferLineForm().Quantity);

        var line = new PurchaseOrderLineForm { ItemCode = "ITEM-1" };
        Assert.NotEmpty(Validate(line));
        line.Quantity = 2;
        Assert.Empty(Validate(line));
    }

    private static List<ValidationResult> Validate(object value)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(value, new ValidationContext(value), results, true);
        return results;
    }

    [Fact]
    public void EmptyPlaceholderRowsAreRemovedAndIncompleteRowsRemain()
    {
        var purchase = new PurchaseOrderForm { Lines = [
            new() { ItemCode = "ITEM-1", Quantity = 2 }, new(),
            new() { ItemCode = "", Quantity = 3 }, new() ] };
        var direct = new DirectReceivingForm { Lines = [
            new(), new() { ItemCode = "ITEM-1", Quantity = 1 }, new(), new() ] };
        var transfer = new StockTransferForm { Lines = [
            new(), new() { ItemCode = "ITEM-1", Quantity = 1 }, new(), new() ] };
        var opening = new OpeningStockForm { Lines = [
            new(), new() { ItemName = "Incomplete" }, new(), new() ] };

        EntryLineCleaner.RemoveEmpty(purchase);
        EntryLineCleaner.RemoveEmpty(direct);
        EntryLineCleaner.RemoveEmpty(transfer);
        EntryLineCleaner.RemoveEmpty(opening);

        Assert.Equal(2, purchase.Lines.Count);
        Assert.Single(direct.Lines);
        Assert.Single(transfer.Lines);
        Assert.Single(opening.Lines);
    }
}
