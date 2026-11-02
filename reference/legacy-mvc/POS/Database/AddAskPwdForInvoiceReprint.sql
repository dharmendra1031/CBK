-- Run in each intended application database BEFORE deploying the updated model.
-- Default Y retains the existing invoice reprint password prompt.
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.POS_AppSetup',N'U') IS NULL THROW 57700,'Select the application database containing POS_AppSetup.',1;
 IF COL_LENGTH(N'dbo.POS_AppSetup',N'AskPwdForInvoiceReprint') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_AppSetup ADD AskPwdForInvoiceReprint nvarchar(1) NOT NULL CONSTRAINT DF_POS_AppSetup_AskPwdForInvoiceReprint DEFAULT(N''Y'') WITH VALUES;');
 IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.POS_AppSetup') AND name=N'CK_POS_AppSetup_AskPwdForInvoiceReprint')
  EXEC(N'ALTER TABLE dbo.POS_AppSetup WITH CHECK ADD CONSTRAINT CK_POS_AppSetup_AskPwdForInvoiceReprint CHECK(AskPwdForInvoiceReprint COLLATE Latin1_General_100_BIN2 IN(N''Y'',N''N''));');
 COMMIT;
 SELECT DB_NAME() DatabaseName,name,max_length,is_nullable FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.POS_AppSetup') AND name=N'AskPwdForInvoiceReprint';
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
