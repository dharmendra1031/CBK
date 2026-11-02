-- Run in each intended application database BEFORE deploying the invoice reprint page.
-- Four audit fields only. ReprintDate is the UTC time of successful PDF generation.
-- Audit records are retained independently of the original invoice.
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.POS_DayMast',N'U') IS NULL OR OBJECT_ID(N'dbo.POS_AppSetup',N'U') IS NULL
  THROW 57710,'Select the application database containing POS_DayMast and POS_AppSetup.',1;
 IF OBJECT_ID(N'dbo.POS_InvoiceReprintLog',N'U') IS NULL
 BEGIN
  CREATE TABLE dbo.POS_InvoiceReprintLog
  (
   ReprintDate datetime2(0) NOT NULL CONSTRAINT DF_POS_InvoiceReprintLog_Date DEFAULT(SYSUTCDATETIME()),
   InvoiceNo int NOT NULL,
   UserName nvarchar(100) NOT NULL,
   Store_Code nvarchar(50) NOT NULL
  );
 END;
 IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID(N'dbo.POS_InvoiceReprintLog') AND name=N'IX_POS_InvoiceReprintLog_StoreDate')
  CREATE NONCLUSTERED INDEX IX_POS_InvoiceReprintLog_StoreDate ON dbo.POS_InvoiceReprintLog(Store_Code,ReprintDate) INCLUDE(InvoiceNo,UserName);
 COMMIT;
 SELECT DB_NAME() DatabaseName,name ColumnName FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.POS_InvoiceReprintLog') ORDER BY column_id;
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
