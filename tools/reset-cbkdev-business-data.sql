-- Development only. Run with sqlcmd against (localdb)\MSSQLLocalDB / CBKDev.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
IF DB_NAME() <> N'CBKDev'
    THROW 51000, 'This reset is limited to CBKDev.', 1;

SET XACT_ABORT ON;
BEGIN TRANSACTION;

DELETE FROM dbo.StockTransferDetails;
DELETE FROM dbo.StockTransfers;
DELETE FROM dbo.StockTransactions;
DELETE FROM dbo.Stocks;
DELETE FROM dbo.ReceivingDetails;
DELETE FROM dbo.Receivings;
DELETE FROM dbo.PurchaseOrderDetails;
DELETE FROM dbo.PurchaseOrders;
DELETE FROM dbo.OpeningStockDetails;
DELETE FROM dbo.OpeningStocks;
DELETE FROM dbo.Items;
DELETE FROM dbo.Brands;
DELETE FROM dbo.Categories;
DELETE FROM dbo.Suppliers;
DELETE FROM dbo.Units;
DELETE FROM dbo.AspNetUserClaims WHERE ClaimType = N'CBK.LocationId';
DELETE FROM dbo.Locations;

COMMIT TRANSACTION;
