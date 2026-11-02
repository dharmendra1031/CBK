-- Run CreateCountryMaster.sql first. Existing items retain NULL (no country).
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.POS_ITEM',N'U') IS NULL OR OBJECT_ID(N'dbo.POS_Country',N'U') IS NULL
  THROW 57410,'POS_ITEM and POS_Country must exist in the selected application database.',1;
 IF COL_LENGTH(N'dbo.POS_ITEM',N'CountryId') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_ITEM ADD CountryId int NULL;');
 IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID(N'dbo.POS_ITEM') AND name=N'FK_POS_ITEM_Country')
  EXEC(N'ALTER TABLE dbo.POS_ITEM WITH CHECK ADD CONSTRAINT FK_POS_ITEM_Country FOREIGN KEY(CountryId) REFERENCES dbo.POS_Country(CountryId);');
 COMMIT;
 SELECT DB_NAME() DatabaseName,name,is_nullable FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.POS_ITEM') AND name=N'CountryId';
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
