-- Run against each intended application database before deploying the updated EF model.
-- Existing messages and their nullability/collation are preserved. Longer columns are not shrunk.
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.POS_AppSetup',N'U') IS NULL THROW 57300,'POS_AppSetup table not found. Select the application database.',1;
 DECLARE @Name sysname,@Length smallint,@Nullable bit,@Collation sysname,@Type sysname,@Sql nvarchar(max);
 DECLARE MessageColumns CURSOR LOCAL FAST_FORWARD FOR
 SELECT C.name,C.max_length,C.is_nullable,C.collation_name,T.name FROM sys.columns C
 JOIN sys.types T ON C.user_type_id=T.user_type_id
 WHERE C.object_id=OBJECT_ID(N'dbo.POS_AppSetup') AND C.name IN(N'InvMes1',N'InvMes2');
 IF (SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.POS_AppSetup') AND name IN(N'InvMes1',N'InvMes2'))<>2
 THROW 57301,'Invoice message columns are missing.',1;
 OPEN MessageColumns;
 FETCH NEXT FROM MessageColumns INTO @Name,@Length,@Nullable,@Collation,@Type;
 WHILE @@FETCH_STATUS=0
 BEGIN
  IF @Type<>N'nvarchar' THROW 57302,'Unexpected message column type; review schema before migration.',1;
  IF @Length<>-1 AND @Length<2000
  BEGIN
   SET @Sql=N'ALTER TABLE dbo.POS_AppSetup ALTER COLUMN '+QUOTENAME(@Name)+N' nvarchar(1000) COLLATE '+@Collation+CASE WHEN @Nullable=1 THEN N' NULL;' ELSE N' NOT NULL;' END;
   EXEC sys.sp_executesql @Sql;
  END;
  FETCH NEXT FROM MessageColumns INTO @Name,@Length,@Nullable,@Collation,@Type;
 END;
 CLOSE MessageColumns; DEALLOCATE MessageColumns;
 COMMIT;
 SELECT DB_NAME() DatabaseName,name,max_length/2 CharacterLimit FROM sys.columns
 WHERE object_id=OBJECT_ID(N'dbo.POS_AppSetup') AND name IN(N'InvMes1',N'InvMes2');
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
