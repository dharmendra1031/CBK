-- Select the intended application database. This creates only the new country master.
SET XACT_ABORT ON;
BEGIN TRY
 BEGIN TRANSACTION;
 IF OBJECT_ID(N'dbo.POS_Country',N'U') IS NULL
 BEGIN
  CREATE TABLE dbo.POS_Country
  (
   CountryId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_POS_Country PRIMARY KEY,
   CountryNameEng nvarchar(100) NOT NULL,
   CountryNameArb nvarchar(100) NOT NULL,
   CONSTRAINT CK_POS_Country_English_NotBlank CHECK(LEN(LTRIM(RTRIM(CountryNameEng)))>0),
   CONSTRAINT CK_POS_Country_Arabic_NotBlank CHECK(LEN(LTRIM(RTRIM(CountryNameArb)))>0),
   CONSTRAINT UQ_POS_Country_English UNIQUE(CountryNameEng),
   CONSTRAINT UQ_POS_Country_Arabic UNIQUE(CountryNameArb)
  );
 END;
 COMMIT;
 SELECT DB_NAME() DatabaseName,C.name ColumnName,T.name DataType,C.max_length,C.is_identity
 FROM sys.columns C JOIN sys.types T ON T.user_type_id=C.user_type_id WHERE C.object_id=OBJECT_ID(N'dbo.POS_Country');
END TRY
BEGIN CATCH
 IF XACT_STATE()<>0 ROLLBACK;
 THROW;
END CATCH;
