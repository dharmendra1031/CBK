-- Run in the intended application database before deploying item discount code.
-- Adds only nullable audit fields. Existing invoice amounts and stock are unchanged.
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.POS_AppSetup',N'U') IS NULL
  THROW 57500,'Select the application database.',1;
 IF COL_LENGTH(N'dbo.POS_AppSetup',N'PerItemDiscountInGrid') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_AppSetup ADD PerItemDiscountInGrid nvarchar(1) NOT NULL CONSTRAINT DF_POS_AppSetup_PerItemDiscountInGrid DEFAULT(N''N'') WITH VALUES;');
 IF OBJECT_ID(N'dbo.POS_TempDayTran',N'U') IS NULL THROW 57501,'Missing POS_TempDayTran.',1;
 IF COL_LENGTH(N'dbo.POS_TempDayTran',N'ItemDiscountMode') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_TempDayTran ADD ItemDiscountMode nvarchar(1) NULL;');
 IF COL_LENGTH(N'dbo.POS_TempDayTran',N'ItemDiscountValue') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_TempDayTran ADD ItemDiscountValue decimal(18,3) NULL;');
 IF COL_LENGTH(N'dbo.POS_TempDayTran',N'ItemDiscountAmount') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_TempDayTran ADD ItemDiscountAmount decimal(18,3) NULL;');
 IF OBJECT_ID(N'dbo.POS_DayTran',N'U') IS NULL THROW 57501,'Missing POS_DayTran.',1;
 IF COL_LENGTH(N'dbo.POS_DayTran',N'ItemDiscountMode') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_DayTran ADD ItemDiscountMode nvarchar(1) NULL;');
 IF COL_LENGTH(N'dbo.POS_DayTran',N'ItemDiscountValue') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_DayTran ADD ItemDiscountValue decimal(18,3) NULL;');
 IF COL_LENGTH(N'dbo.POS_DayTran',N'ItemDiscountAmount') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_DayTran ADD ItemDiscountAmount decimal(18,3) NULL;');
 IF OBJECT_ID(N'dbo.POS_HoldInvoice',N'U') IS NULL THROW 57501,'Missing POS_HoldInvoice.',1;
 IF COL_LENGTH(N'dbo.POS_HoldInvoice',N'ItemDiscountMode') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_HoldInvoice ADD ItemDiscountMode nvarchar(1) NULL;');
 IF COL_LENGTH(N'dbo.POS_HoldInvoice',N'ItemDiscountValue') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_HoldInvoice ADD ItemDiscountValue decimal(18,3) NULL;');
 IF COL_LENGTH(N'dbo.POS_HoldInvoice',N'ItemDiscountAmount') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_HoldInvoice ADD ItemDiscountAmount decimal(18,3) NULL;');
 COMMIT;
 SELECT DB_NAME() AS DatabaseName,N'Item discount fields ready' AS Result;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
