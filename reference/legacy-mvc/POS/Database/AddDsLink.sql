-- Run in each intended application database BEFORE deploying the updated model.
-- LINK amounts use their own nullable column; old NULL values are read as zero.
-- Previously saved LINK-only amounts are moved out of Ds_Amount2 without changing totals.
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.POS_DayMast',N'U') IS NULL
  THROW 57800,'Select the application database containing POS_DayMast.',1;
 IF COL_LENGTH(N'dbo.POS_DayMast',N'Ds_Link') IS NULL
  EXEC(N'ALTER TABLE dbo.POS_DayMast ADD Ds_Link decimal(18,3) NULL CONSTRAINT DF_POS_DayMast_Ds_Link DEFAULT(0);');
 -- Dynamic SQL permits adding and using the column in the same batch.
 EXEC(N'
  IF EXISTS(SELECT 1 FROM dbo.POS_DayMast WITH(UPDLOCK,HOLDLOCK)
    WHERE UPPER(LTRIM(RTRIM(Ds_PayMode)))=N''LINK'' AND ISNULL(Ds_Amount2,0)<>0
      AND ISNULL(Ds_Link,0)<>0 AND Ds_Link<>Ds_Amount2)
   THROW 57801,''Conflicting LINK amounts found. Review before migration.'',1;
  UPDATE dbo.POS_DayMast
   SET Ds_Link=COALESCE(NULLIF(Ds_Link,0),Ds_Amount2),Ds_Amount2=0
   WHERE UPPER(LTRIM(RTRIM(Ds_PayMode)))=N''LINK'' AND ISNULL(Ds_Amount2,0)<>0;
 ');
 COMMIT;
 SELECT DB_NAME() DatabaseName,name,precision,scale,is_nullable
 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.POS_DayMast') AND name=N'Ds_Link';
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
