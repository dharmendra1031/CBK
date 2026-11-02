USE [POSDBM];
GO

/*
    DAMAGE VOUCHER - STORE-WISE NUMBERING + SAVE/EDIT/CANCEL FLOW

    Important:
    - Transfer Voucher procedures are NOT changed.
    - DAMAGE voucher number is unique per From Store.
    - Header/Detail/Stock/Transaction Log are written in one SQL transaction.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

/* Required working inventory objects. */
IF OBJECT_ID('dbo.POS_InventoryVoucherHD', 'U') IS NULL
    THROW 52000, 'POS_InventoryVoucherHD is missing. Run the working Transfer Voucher SQL first.', 1;
GO
IF OBJECT_ID('dbo.POS_InventoryVoucherDTL', 'U') IS NULL
    THROW 52001, 'POS_InventoryVoucherDTL is missing. Run the working Transfer Voucher SQL first.', 1;
GO
IF OBJECT_ID('dbo.POS_Stock', 'U') IS NULL
    THROW 52002, 'POS_Stock is missing.', 1;
GO
IF OBJECT_ID('dbo.POS_Stores_definition', 'U') IS NULL
    THROW 52003, 'POS_Stores_definition is missing.', 1;
GO
IF OBJECT_ID('dbo.POS_ITEM', 'U') IS NULL OR OBJECT_ID('dbo.POS_ItemPacking', 'U') IS NULL OR OBJECT_ID('dbo.POS_UOM', 'U') IS NULL
    THROW 52004, 'POS item/UOM master tables are missing.', 1;
GO
IF OBJECT_ID('dbo.POS_Suppliers', 'U') IS NULL
    THROW 52005, 'POS_Suppliers is missing.', 1;
GO
IF TYPE_ID('dbo.POS_InventoryVoucherItemType') IS NULL
    THROW 52006, 'POS_InventoryVoucherItemType is missing. Run the working Transfer Voucher SQL first.', 1;
GO

/* =========================================================
   1. DAMAGE HEADER FIELDS
   ========================================================= */
IF COL_LENGTH('dbo.POS_InventoryVoucherHD', 'SupplierName') IS NULL
    ALTER TABLE dbo.POS_InventoryVoucherHD ADD SupplierName NVARCHAR(250) NULL;
GO
IF COL_LENGTH('dbo.POS_InventoryVoucherHD', 'ReferenceNo') IS NULL
    ALTER TABLE dbo.POS_InventoryVoucherHD ADD ReferenceNo NVARCHAR(50) NULL;
GO
IF COL_LENGTH('dbo.POS_InventoryVoucherHD', 'ReferenceDate') IS NULL
    ALTER TABLE dbo.POS_InventoryVoucherHD ADD ReferenceDate DATE NULL;
GO
IF COL_LENGTH('dbo.POS_InventoryVoucherHD', 'Description') IS NULL
    ALTER TABLE dbo.POS_InventoryVoucherHD ADD Description NVARCHAR(500) NULL;
GO
IF COL_LENGTH('dbo.POS_InventoryVoucherHD', 'InvoiceType') IS NULL
    ALTER TABLE dbo.POS_InventoryVoucherHD ADD InvoiceType NVARCHAR(20) NULL;
GO

/* POS_Stock must already be the store-wise ledger used by Transfer Voucher. */
IF COL_LENGTH('dbo.POS_Stock', 'Store_Code') IS NULL
    THROW 52001, 'POS_Stock.Store_Code is missing. Run the working Transfer Voucher SQL first.', 1;
GO
IF COL_LENGTH('dbo.POS_Stock', 'Store_Name') IS NULL
    THROW 52002, 'POS_Stock.Store_Name is missing. Run the working Transfer Voucher SQL first.', 1;
GO

/* =========================================================
   2. STORE-WISE DAMAGE UNIQUE NUMBER
   Existing non-DAMAGE voucher numbering remains unchanged.
   ========================================================= */
IF EXISTS
(
    SELECT FromStoreCode, VoucherNo
    FROM dbo.POS_InventoryVoucherHD
    WHERE VoucherType = 'DAMAGE'
      AND FromStoreCode IS NOT NULL
    GROUP BY FromStoreCode, VoucherNo
    HAVING COUNT(*) > 1
)
    THROW 52003, 'Duplicate DAMAGE VoucherNo already exists inside the same store. Fix duplicates before running this script.', 1;
GO

IF EXISTS
(
    SELECT VoucherType, VoucherNo
    FROM dbo.POS_InventoryVoucherHD
    WHERE VoucherType <> 'DAMAGE'
    GROUP BY VoucherType, VoucherNo
    HAVING COUNT(*) > 1
)
    THROW 52004, 'Duplicate non-DAMAGE VoucherNo exists. Fix duplicates before running this script.', 1;
GO

/* Drop only old unique indexes/constraints whose key is exactly VoucherType + VoucherNo. */
DECLARE @DropSql NVARCHAR(MAX) = N'';

;WITH ExactTypeNoIndex AS
(
    SELECT
        i.name,
        i.is_unique_constraint,
        KeyCount = SUM(CASE WHEN ic.is_included_column = 0 THEN 1 ELSE 0 END),
        VoucherTypeCount = SUM(CASE WHEN ic.is_included_column = 0 AND c.name = 'VoucherType' THEN 1 ELSE 0 END),
        VoucherNoCount = SUM(CASE WHEN ic.is_included_column = 0 AND c.name = 'VoucherNo' THEN 1 ELSE 0 END)
    FROM sys.indexes i
    INNER JOIN sys.index_columns ic
        ON ic.object_id = i.object_id AND ic.index_id = i.index_id
    INNER JOIN sys.columns c
        ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID('dbo.POS_InventoryVoucherHD')
      AND i.is_unique = 1
      AND i.is_primary_key = 0
    GROUP BY i.name, i.is_unique_constraint
)
SELECT @DropSql = @DropSql +
    CASE WHEN is_unique_constraint = 1
         THEN N'ALTER TABLE dbo.POS_InventoryVoucherHD DROP CONSTRAINT ' + QUOTENAME(name) + N';' + CHAR(13)
         ELSE N'DROP INDEX ' + QUOTENAME(name) + N' ON dbo.POS_InventoryVoucherHD;' + CHAR(13)
    END
FROM ExactTypeNoIndex
WHERE KeyCount = 2
  AND VoucherTypeCount = 1
  AND VoucherNoCount = 1;

IF NULLIF(@DropSql, N'') IS NOT NULL
    EXEC sys.sp_executesql @DropSql;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.POS_InventoryVoucherHD')
      AND name = 'UX_POS_InventoryVoucherHD_DamageStoreNo'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_POS_InventoryVoucherHD_DamageStoreNo
        ON dbo.POS_InventoryVoucherHD(VoucherType, FromStoreCode, VoucherNo)
        WHERE VoucherType = N'DAMAGE' AND FromStoreCode IS NOT NULL;
END
GO

IF EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.POS_InventoryVoucherHD')
      AND name = 'UX_POS_InventoryVoucherHD_NonDamageTypeNo'
)
    DROP INDEX UX_POS_InventoryVoucherHD_NonDamageTypeNo ON dbo.POS_InventoryVoucherHD;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.POS_InventoryVoucherHD')
      AND name = 'UX_POS_InventoryVoucherHD_TransferNo'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_POS_InventoryVoucherHD_TransferNo
        ON dbo.POS_InventoryVoucherHD(VoucherNo)
        WHERE VoucherType = N'TRANSFER';
END
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.POS_InventoryVoucherHD')
      AND name = 'UX_POS_InventoryVoucherHD_SupplierReturnNo'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_POS_InventoryVoucherHD_SupplierReturnNo
        ON dbo.POS_InventoryVoucherHD(VoucherNo)
        WHERE VoucherType = N'SUPPLIER_RETURN';
END
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.POS_InventoryVoucherHD')
      AND name = 'UX_POS_InventoryVoucherHD_FreeIssueNo'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_POS_InventoryVoucherHD_FreeIssueNo
        ON dbo.POS_InventoryVoucherHD(VoucherNo)
        WHERE VoucherType = N'FREE_ISSUE';
END
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.POS_InventoryVoucherHD')
      AND name = 'IX_POS_InventoryVoucherHD_DamageStoreSearch'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_POS_InventoryVoucherHD_DamageStoreSearch
        ON dbo.POS_InventoryVoucherHD(VoucherType, FromStoreCode, VoucherNo DESC)
        INCLUDE(VoucherID, VoucherDate, SupplierCode, ReferenceNo, NetCost, NetSale, Status);
END
GO

/* Edit/cancel audit tables used by the existing Transfer flow. */
IF OBJECT_ID('dbo.POS_InventoryVoucherHD_LOG', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.POS_InventoryVoucherHD_LOG
    (
        LogID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        LogAction NVARCHAR(20) NOT NULL,
        LoggedBy NVARCHAR(50) NULL,
        LoggedDate DATETIME NOT NULL DEFAULT(GETDATE()),
        VoucherID INT NOT NULL,
        VoucherNo INT NOT NULL,
        VoucherType NVARCHAR(20) NOT NULL,
        VoucherDate DATETIME NOT NULL,
        FinancialYear NVARCHAR(20) NULL,
        FromStoreCode NVARCHAR(20) NULL,
        FromStoreName NVARCHAR(150) NULL,
        ToStoreCode NVARCHAR(20) NULL,
        ToStoreName NVARCHAR(150) NULL,
        SupplierCode NVARCHAR(20) NULL,
        NetCost DECIMAL(18,3) NOT NULL,
        NetSale DECIMAL(18,3) NOT NULL,
        Remarks NVARCHAR(300) NULL,
        IsChecked BIT NOT NULL,
        Status NVARCHAR(20) NOT NULL,
        CreatedBy NVARCHAR(50) NULL,
        CreatedDate DATETIME NOT NULL,
        ModifiedBy NVARCHAR(50) NULL,
        ModifiedDate DATETIME NULL,
        EditCount INT NOT NULL,
        CancelledBy NVARCHAR(50) NULL,
        CancelledDate DATETIME NULL,
        CancelReason NVARCHAR(300) NULL
    );
END
GO

IF OBJECT_ID('dbo.POS_InventoryVoucherDTL_LOG', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.POS_InventoryVoucherDTL_LOG
    (
        LogDTLID BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        LogAction NVARCHAR(20) NOT NULL,
        LoggedBy NVARCHAR(50) NULL,
        LoggedDate DATETIME NOT NULL DEFAULT(GETDATE()),
        VoucherDTLID INT NOT NULL,
        VoucherID INT NOT NULL,
        SNo INT NOT NULL,
        ProductNo NVARCHAR(20) NOT NULL,
        Barcode NVARCHAR(20) NOT NULL,
        ItemName NVARCHAR(250) NULL,
        Uomid INT NOT NULL,
        UomName NVARCHAR(100) NULL,
        Qty DECIMAL(18,3) NOT NULL,
        Packing DECIMAL(18,3) NOT NULL,
        UnitCost DECIMAL(18,3) NOT NULL,
        UnitPrice DECIMAL(18,3) NOT NULL,
        TotalCost DECIMAL(18,3) NOT NULL,
        TotalSale DECIMAL(18,3) NOT NULL,
        SupplierCode NVARCHAR(20) NULL,
        SupplierName NVARCHAR(250) NULL,
        LineRemarks NVARCHAR(250) NULL
    );
END
GO

/* =========================================================
   3. INVENTORY TRANSACTION LOG
   ========================================================= */
IF OBJECT_ID('dbo.POS_InventoryTranLog', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.POS_InventoryTranLog
    (
        LogID           BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_POS_InventoryTranLog PRIMARY KEY,
        VoucherID       INT NOT NULL,
        VoucherNo       INT NOT NULL,
        VoucherType     NVARCHAR(20) NOT NULL,
        TranDate        DATETIME NOT NULL,
        StoreCode       NVARCHAR(20) NOT NULL,
        RefStoreCode    NVARCHAR(20) NULL,
        SupplierCode    NVARCHAR(20) NULL,
        ItemCode        NVARCHAR(20) NOT NULL,
        Uomid           INT NOT NULL,
        Direction       NVARCHAR(3) NOT NULL,
        QtyIn           DECIMAL(18,3) NOT NULL CONSTRAINT DF_POS_InventoryTranLog_QtyIn DEFAULT(0),
        QtyOut          DECIMAL(18,3) NOT NULL CONSTRAINT DF_POS_InventoryTranLog_QtyOut DEFAULT(0),
        BalanceQty      DECIMAL(18,3) NOT NULL,
        Remarks         NVARCHAR(300) NULL,
        IsReversal      BIT NOT NULL CONSTRAINT DF_POS_InventoryTranLog_IsReversal DEFAULT(0),
        ReverseOfLogID  BIGINT NULL,
        CreatedBy       NVARCHAR(50) NULL,
        CreatedDate     DATETIME NOT NULL CONSTRAINT DF_POS_InventoryTranLog_CreatedDate DEFAULT(GETDATE()),
        CONSTRAINT FK_POS_InventoryTranLog_HD FOREIGN KEY(VoucherID) REFERENCES dbo.POS_InventoryVoucherHD(VoucherID),
        CONSTRAINT CK_POS_InventoryTranLog_Direction CHECK(Direction IN ('IN','OUT'))
    );
END
GO

IF COL_LENGTH('dbo.POS_InventoryTranLog', 'RefStoreCode') IS NULL
    ALTER TABLE dbo.POS_InventoryTranLog ADD RefStoreCode NVARCHAR(20) NULL;
GO
IF COL_LENGTH('dbo.POS_InventoryTranLog', 'SupplierCode') IS NULL
    ALTER TABLE dbo.POS_InventoryTranLog ADD SupplierCode NVARCHAR(20) NULL;
GO
IF COL_LENGTH('dbo.POS_InventoryTranLog', 'IsReversal') IS NULL
    ALTER TABLE dbo.POS_InventoryTranLog ADD IsReversal BIT NOT NULL CONSTRAINT DF_POS_InventoryTranLog_IsReversal_2 DEFAULT(0) WITH VALUES;
GO
IF COL_LENGTH('dbo.POS_InventoryTranLog', 'ReverseOfLogID') IS NULL
    ALTER TABLE dbo.POS_InventoryTranLog ADD ReverseOfLogID BIGINT NULL;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.POS_InventoryTranLog')
      AND name = 'IX_POS_InventoryTranLog_DamageVoucher'
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_POS_InventoryTranLog_DamageVoucher
        ON dbo.POS_InventoryTranLog(VoucherType, StoreCode, VoucherNo, ItemCode, Uomid)
        INCLUDE(Direction, QtyIn, QtyOut, IsReversal, ReverseOfLogID, CreatedDate);
END
GO

/* =========================================================
   4. GET NEXT DAMAGE NO - STORE WISE
   ========================================================= */
CREATE OR ALTER PROCEDURE dbo.sp_POS_GetNextDamageVoucherNo
(
    @FromStoreCode NVARCHAR(20)
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @FromStoreCode = NULLIF(LTRIM(RTRIM(ISNULL(@FromStoreCode, ''))), '');

    IF @FromStoreCode IS NULL
        THROW 52010, 'Store Code is required.', 1;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.POS_Stores_definition
        WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode
    )
        THROW 52011, 'Invalid Store Code.', 1;

    SELECT ISNULL(MAX(VoucherNo), 0) + 1 AS VoucherNo
    FROM dbo.POS_InventoryVoucherHD
    WHERE VoucherType = 'DAMAGE'
      AND FromStoreCode = @FromStoreCode;
END
GO

/* =========================================================
   5. SAVE / EDIT DAMAGE VOUCHER
   ========================================================= */
CREATE OR ALTER PROCEDURE dbo.sp_POS_SaveDamageVoucher
(
    @TransType          NVARCHAR(10),
    @VoucherNo          INT = NULL,
    @VoucherDate        DATETIME,
    @FinancialYear      NVARCHAR(20) = NULL,
    @FromStoreCode      NVARCHAR(20),
    @SupplierCode       NVARCHAR(20) = NULL,
    @ReferenceNo        NVARCHAR(50) = NULL,
    @ReferenceDate      DATE = NULL,
    @Description        NVARCHAR(500),
    @InvoiceType        NVARCHAR(20) = 'Credit',
    @Remarks            NVARCHAR(300) = NULL,
    @IsChecked          BIT = 0,
    @UserName           NVARCHAR(50) = NULL,
    @Items              dbo.POS_InventoryVoucherItemType READONLY
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @TransType = UPPER(LTRIM(RTRIM(ISNULL(@TransType, ''))));
    SET @FinancialYear = NULLIF(LTRIM(RTRIM(ISNULL(@FinancialYear, ''))), '');
    SET @FromStoreCode = NULLIF(LTRIM(RTRIM(ISNULL(@FromStoreCode, ''))), '');
    SET @SupplierCode = NULLIF(LTRIM(RTRIM(ISNULL(@SupplierCode, ''))), '');
    SET @ReferenceNo = NULLIF(LTRIM(RTRIM(ISNULL(@ReferenceNo, ''))), '');
    SET @Description = NULLIF(LTRIM(RTRIM(ISNULL(@Description, ''))), '');
    SET @InvoiceType = UPPER(LTRIM(RTRIM(ISNULL(@InvoiceType, 'CREDIT'))));
    SET @Remarks = NULLIF(LTRIM(RTRIM(ISNULL(@Remarks, ''))), '');
    SET @UserName = NULLIF(LTRIM(RTRIM(ISNULL(@UserName, ''))), '');

    IF @TransType NOT IN ('NEW','EDIT')
        THROW 52020, 'TransType must be NEW or EDIT.', 1;
    IF @FromStoreCode IS NULL
        THROW 52021, 'Store Code is required.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.POS_Stores_definition WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode)
        THROW 52022, 'Invalid Store Code.', 1;
    IF @VoucherDate IS NULL
        THROW 52023, 'Transaction Date is required.', 1;
    IF CONVERT(DATE, @VoucherDate) > CONVERT(DATE, GETDATE())
        THROW 52024, 'Future Transaction Date is not allowed.', 1;
    IF @ReferenceDate IS NOT NULL AND @ReferenceDate > CONVERT(DATE, GETDATE())
        THROW 52025, 'Future Reference Date is not allowed.', 1;
    IF @Description IS NULL
        THROW 52026, 'Description is required.', 1;
    IF @InvoiceType NOT IN ('CASH','CREDIT')
        THROW 52027, 'Invoice Type must be Cash or Credit.', 1;
    IF ISNULL(@IsChecked, 0) = 0
        THROW 52028, 'Checked confirmation is required.', 1;
    IF NOT EXISTS (SELECT 1 FROM @Items)
        THROW 52029, 'At least one item is required.', 1;
    IF EXISTS
    (
        SELECT 1 FROM @Items
        WHERE NULLIF(LTRIM(RTRIM(ProductNo)), '') IS NULL
           OR NULLIF(LTRIM(RTRIM(Barcode)), '') IS NULL
           OR Uomid <= 0
           OR Qty <= 0
    )
        THROW 52030, 'Product, Barcode, UOM and positive Qty are required for every row.', 1;
    IF EXISTS
    (
        SELECT LTRIM(RTRIM(ProductNo)), LTRIM(RTRIM(Barcode)), Uomid
        FROM @Items
        GROUP BY LTRIM(RTRIM(ProductNo)), LTRIM(RTRIM(Barcode)), Uomid
        HAVING COUNT(*) > 1
    )
        THROW 52031, 'Duplicate Product/Barcode/UOM is not allowed.', 1;
    IF EXISTS
    (
        SELECT LTRIM(RTRIM(Barcode)), Uomid
        FROM @Items
        GROUP BY LTRIM(RTRIM(Barcode)), Uomid
        HAVING COUNT(*) > 1
    )
        THROW 52032, 'Duplicate Barcode/UOM stock row is not allowed.', 1;

    IF @SupplierCode IS NOT NULL
       AND NOT EXISTS
       (
           SELECT 1 FROM dbo.POS_Suppliers
           WHERE LTRIM(RTRIM(SUPP_CODE)) = @SupplierCode
       )
        THROW 52033, 'Invalid Supplier Code.', 1;

    /* Exact Item + Barcode + UOM master mapping check. */
    IF EXISTS
    (
        SELECT 1
        FROM @Items l
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM dbo.POS_ItemPacking p
            INNER JOIN dbo.POS_ITEM i
                ON LTRIM(RTRIM(i.Product_No)) = LTRIM(RTRIM(p.Product_No))
            INNER JOIN dbo.POS_UOM u
                ON u.UOM_ID = p.UnitID
            WHERE LTRIM(RTRIM(p.Product_No)) = LTRIM(RTRIM(l.ProductNo))
              AND LTRIM(RTRIM(p.BarCode)) = LTRIM(RTRIM(l.Barcode))
              AND p.UnitID = l.Uomid
        )
    )
        THROW 52034, 'Invalid Product/Barcode/UOM mapping found.', 1;

    DECLARE
        @Now DATETIME = GETDATE(),
        @VoucherID INT = NULL,
        @FinalVoucherNo INT = NULL,
        @FromStoreName NVARCHAR(150),
        @SupplierName NVARCHAR(250),
        @ExistingStatus NVARCHAR(20),
        @NetCost DECIMAL(18,3),
        @NetSale DECIMAL(18,3);

    SELECT TOP 1 @FromStoreName = Store_Name
    FROM dbo.POS_Stores_definition
    WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode;

    SELECT TOP 1 @SupplierName = COALESCE(NULLIF(SUPP_NAME_ENG, ''), NULLIF(SUPP_NAME, ''), SUPP_CODE)
    FROM dbo.POS_Suppliers
    WHERE @SupplierCode IS NOT NULL
      AND LTRIM(RTRIM(SUPP_CODE)) = @SupplierCode;

    SELECT
        SNo,
        LTRIM(RTRIM(ProductNo)) AS ProductNo,
        LTRIM(RTRIM(Barcode)) AS Barcode,
        NULLIF(LTRIM(RTRIM(ItemName)), '') AS ItemName,
        Uomid,
        NULLIF(LTRIM(RTRIM(UomName)), '') AS UomName,
        CAST(Qty AS DECIMAL(18,3)) AS Qty,
        CAST(CASE WHEN ISNULL(Packing, 0) <= 0 THEN 1 ELSE Packing END AS DECIMAL(18,3)) AS Packing,
        CAST(ISNULL(UnitCost, 0) AS DECIMAL(18,3)) AS UnitCost,
        CAST(ISNULL(UnitPrice, 0) AS DECIMAL(18,3)) AS UnitPrice,
        NULLIF(LTRIM(RTRIM(SupplierCode)), '') AS SupplierCode,
        NULLIF(LTRIM(RTRIM(SupplierName)), '') AS SupplierName,
        NULLIF(LTRIM(RTRIM(LineRemarks)), '') AS LineRemarks
    INTO #Lines
    FROM @Items;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @TransType = 'EDIT'
        BEGIN
            IF ISNULL(@VoucherNo, 0) <= 0
                THROW 52035, 'Voucher No is required for edit.', 1;

            SELECT TOP 1
                @VoucherID = VoucherID,
                @FinalVoucherNo = VoucherNo,
                @ExistingStatus = Status
            FROM dbo.POS_InventoryVoucherHD WITH (UPDLOCK, HOLDLOCK)
            WHERE VoucherType = 'DAMAGE'
              AND FromStoreCode = @FromStoreCode
              AND VoucherNo = @VoucherNo;

            IF @VoucherID IS NULL
                THROW 52036, 'Damage Voucher not found for selected Store.', 1;
            IF @ExistingStatus = 'CANCELLED'
                THROW 52037, 'Cancelled Damage Voucher cannot be edited.', 1;

            INSERT INTO dbo.POS_InventoryVoucherHD_LOG
            (
                LogAction, LoggedBy, LoggedDate,
                VoucherID, VoucherNo, VoucherType, VoucherDate, FinancialYear,
                FromStoreCode, FromStoreName, ToStoreCode, ToStoreName,
                SupplierCode, NetCost, NetSale, Remarks, IsChecked, Status,
                CreatedBy, CreatedDate, ModifiedBy, ModifiedDate, EditCount,
                CancelledBy, CancelledDate, CancelReason
            )
            SELECT
                'EDIT_BEFORE', @UserName, @Now,
                VoucherID, VoucherNo, VoucherType, VoucherDate, FinancialYear,
                FromStoreCode, FromStoreName, ToStoreCode, ToStoreName,
                SupplierCode, NetCost, NetSale, Remarks, IsChecked, Status,
                CreatedBy, CreatedDate, ModifiedBy, ModifiedDate, EditCount,
                CancelledBy, CancelledDate, CancelReason
            FROM dbo.POS_InventoryVoucherHD
            WHERE VoucherID = @VoucherID;

            INSERT INTO dbo.POS_InventoryVoucherDTL_LOG
            (
                LogAction, LoggedBy, LoggedDate,
                VoucherDTLID, VoucherID, SNo, ProductNo, Barcode, ItemName,
                Uomid, UomName, Qty, Packing, UnitCost, UnitPrice,
                TotalCost, TotalSale, SupplierCode, SupplierName, LineRemarks
            )
            SELECT
                'EDIT_BEFORE', @UserName, @Now,
                VoucherDTLID, VoucherID, SNo, ProductNo, Barcode, ItemName,
                Uomid, UomName, Qty, Packing, UnitCost, UnitPrice,
                TotalCost, TotalSale, SupplierCode, SupplierName, LineRemarks
            FROM dbo.POS_InventoryVoucherDTL
            WHERE VoucherID = @VoucherID;

            /* Restore old DAMAGE effect through a positive reversal ledger row. */
            INSERT INTO dbo.POS_Stock
            (
                Doctype, ItemCode, InvoiceNo, Tran_Date, uomid,
                Purcchase, freeqty, PurchaseReturn, Sales, SalesReturn,
                StockQty, Inventory, Store_Code, Store_Name
            )
            SELECT
                'DAMAGE_EDIT_REV', d.Barcode, @FinalVoucherNo,
                CONVERT(NVARCHAR(15), @VoucherDate, 23), d.Uomid,
                0, 0, 0, 0, 0,
                d.Qty, d.Qty, @FromStoreCode, @FromStoreName
            FROM dbo.POS_InventoryVoucherDTL d
            WHERE d.VoucherID = @VoucherID;

            INSERT INTO dbo.POS_InventoryTranLog
            (
                VoucherID, VoucherNo, VoucherType, TranDate,
                StoreCode, RefStoreCode, SupplierCode, ItemCode, Uomid,
                Direction, QtyIn, QtyOut, BalanceQty, Remarks,
                IsReversal, ReverseOfLogID, CreatedBy, CreatedDate
            )
            SELECT
                @VoucherID, @FinalVoucherNo, 'DAMAGE', @Now,
                @FromStoreCode, NULL, @SupplierCode, d.Barcode, d.Uomid,
                'IN', d.Qty, 0,
                ISNULL((SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)))
                        FROM dbo.POS_Stock s
                        WHERE s.Store_Code = @FromStoreCode
                          AND LTRIM(RTRIM(s.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                          AND s.uomid = d.Uomid), 0),
                'DAMAGE EDIT REVERSAL', 1,
                (
                    SELECT TOP 1 l.LogID
                    FROM dbo.POS_InventoryTranLog l
                    WHERE l.VoucherID = @VoucherID
                      AND l.Direction = 'OUT'
                      AND ISNULL(l.IsReversal, 0) = 0
                      AND LTRIM(RTRIM(l.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                      AND l.Uomid = d.Uomid
                      AND NOT EXISTS
                      (
                          SELECT 1 FROM dbo.POS_InventoryTranLog r
                          WHERE r.ReverseOfLogID = l.LogID
                            AND ISNULL(r.IsReversal, 0) = 1
                      )
                    ORDER BY l.LogID DESC
                ),
                @UserName, @Now
            FROM dbo.POS_InventoryVoucherDTL d
            WHERE d.VoucherID = @VoucherID;

            DELETE FROM dbo.POS_InventoryVoucherDTL
            WHERE VoucherID = @VoucherID;
        END
        ELSE
        BEGIN
            SELECT @FinalVoucherNo = ISNULL(MAX(VoucherNo), 0) + 1
            FROM dbo.POS_InventoryVoucherHD WITH (UPDLOCK, HOLDLOCK)
            WHERE VoucherType = 'DAMAGE'
              AND FromStoreCode = @FromStoreCode;
        END;

        IF @ReferenceNo IS NOT NULL
           AND EXISTS
           (
               SELECT 1
               FROM dbo.POS_InventoryVoucherHD h WITH (UPDLOCK, HOLDLOCK)
               WHERE h.VoucherType = 'DAMAGE'
                 AND h.FromStoreCode = @FromStoreCode
                 AND LTRIM(RTRIM(ISNULL(h.ReferenceNo, ''))) = @ReferenceNo
                 AND h.VoucherID <> ISNULL(@VoucherID, 0)
           )
            THROW 52038, 'Duplicate Reference No is not allowed for the selected Store.', 1;

        /* Server stock validation after old quantity is restored during edit. */
        IF EXISTS
        (
            SELECT 1
            FROM #Lines l
            OUTER APPLY
            (
                SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0))) AS BalanceQty
                FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                WHERE s.Store_Code = @FromStoreCode
                  AND LTRIM(RTRIM(s.ItemCode)) = l.Barcode
                  AND s.uomid = l.Uomid
            ) b
            WHERE ISNULL(b.BalanceQty, 0) < l.Qty
        )
            THROW 52039, 'Insufficient stock in selected Store for one or more items.', 1;

        SELECT
            @NetCost = ISNULL(SUM(Qty * UnitCost), 0),
            @NetSale = ISNULL(SUM(Qty * UnitPrice), 0)
        FROM #Lines;

        IF @TransType = 'NEW'
        BEGIN
            INSERT INTO dbo.POS_InventoryVoucherHD
            (
                VoucherNo, VoucherType, VoucherDate, FinancialYear,
                FromStoreCode, FromStoreName, ToStoreCode, ToStoreName,
                SupplierCode, SupplierName, ReferenceNo, ReferenceDate,
                Description, InvoiceType,
                NetCost, NetSale, Remarks, IsChecked, Status,
                CreatedBy, CreatedDate
            )
            VALUES
            (
                @FinalVoucherNo, 'DAMAGE', @VoucherDate, @FinancialYear,
                @FromStoreCode, @FromStoreName, NULL, NULL,
                @SupplierCode, @SupplierName, @ReferenceNo, @ReferenceDate,
                @Description, CASE @InvoiceType WHEN 'CASH' THEN 'Cash' ELSE 'Credit' END,
                @NetCost, @NetSale, @Remarks, @IsChecked, 'POSTED',
                @UserName, @Now
            );

            SET @VoucherID = SCOPE_IDENTITY();
        END
        ELSE
        BEGIN
            UPDATE dbo.POS_InventoryVoucherHD
            SET VoucherDate = @VoucherDate,
                FinancialYear = @FinancialYear,
                SupplierCode = @SupplierCode,
                SupplierName = @SupplierName,
                ReferenceNo = @ReferenceNo,
                ReferenceDate = @ReferenceDate,
                Description = @Description,
                InvoiceType = CASE @InvoiceType WHEN 'CASH' THEN 'Cash' ELSE 'Credit' END,
                NetCost = @NetCost,
                NetSale = @NetSale,
                Remarks = @Remarks,
                IsChecked = @IsChecked,
                ModifiedBy = @UserName,
                ModifiedDate = @Now,
                EditCount = ISNULL(EditCount, 0) + 1
            WHERE VoucherID = @VoucherID;
        END;

        INSERT INTO dbo.POS_InventoryVoucherDTL
        (
            VoucherID, SNo, ProductNo, Barcode, ItemName,
            Uomid, UomName, Qty, Packing, UnitCost, UnitPrice,
            SupplierCode, SupplierName, LineRemarks
        )
        SELECT
            @VoucherID, SNo, ProductNo, Barcode, ItemName,
            Uomid, UomName, Qty, Packing, UnitCost, UnitPrice,
            SupplierCode, SupplierName, LineRemarks
        FROM #Lines
        ORDER BY SNo;

        INSERT INTO dbo.POS_Stock
        (
            Doctype, ItemCode, InvoiceNo, Tran_Date, uomid,
            Purcchase, freeqty, PurchaseReturn, Sales, SalesReturn,
            StockQty, Inventory, Store_Code, Store_Name
        )
        SELECT
            'DAMAGE_OUT', Barcode, @FinalVoucherNo,
            CONVERT(NVARCHAR(15), @VoucherDate, 23), Uomid,
            0, 0, 0, 0, 0,
            -Qty, -Qty, @FromStoreCode, @FromStoreName
        FROM #Lines;

        INSERT INTO dbo.POS_InventoryTranLog
        (
            VoucherID, VoucherNo, VoucherType, TranDate,
            StoreCode, RefStoreCode, SupplierCode, ItemCode, Uomid,
            Direction, QtyIn, QtyOut, BalanceQty, Remarks,
            IsReversal, ReverseOfLogID, CreatedBy, CreatedDate
        )
        SELECT
            @VoucherID, @FinalVoucherNo, 'DAMAGE', @VoucherDate,
            @FromStoreCode, NULL, @SupplierCode, l.Barcode, l.Uomid,
            'OUT', 0, l.Qty,
            ISNULL((SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)))
                    FROM dbo.POS_Stock s
                    WHERE s.Store_Code = @FromStoreCode
                      AND LTRIM(RTRIM(s.ItemCode)) = l.Barcode
                      AND s.uomid = l.Uomid), 0),
            @Remarks, 0, NULL, @UserName, @Now
        FROM #Lines l;

        COMMIT TRANSACTION;

        SELECT
            1 AS Success,
            @VoucherID AS VoucherID,
            @FinalVoucherNo AS VoucherNo,
            CAST('DAMAGE' AS NVARCHAR(20)) AS VoucherType,
            CASE WHEN @TransType = 'EDIT'
                 THEN 'Damage Voucher updated successfully.'
                 ELSE 'Damage Voucher saved successfully.' END AS Message;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

/* =========================================================
   6. CANCEL DAMAGE VOUCHER
   ========================================================= */
CREATE OR ALTER PROCEDURE dbo.sp_POS_CancelDamageVoucher
(
    @VoucherNo      INT,
    @FromStoreCode  NVARCHAR(20),
    @UserName       NVARCHAR(50) = NULL,
    @Remarks        NVARCHAR(300) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @FromStoreCode = NULLIF(LTRIM(RTRIM(ISNULL(@FromStoreCode, ''))), '');
    SET @UserName = NULLIF(LTRIM(RTRIM(ISNULL(@UserName, ''))), '');
    SET @Remarks = NULLIF(LTRIM(RTRIM(ISNULL(@Remarks, ''))), '');

    IF ISNULL(@VoucherNo, 0) <= 0
        THROW 52050, 'Voucher No is required.', 1;
    IF @FromStoreCode IS NULL
        THROW 52051, 'Store Code is required.', 1;

    DECLARE
        @VoucherID INT,
        @Status NVARCHAR(20),
        @StoreName NVARCHAR(150),
        @SupplierCode NVARCHAR(20),
        @Now DATETIME = GETDATE();

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT TOP 1
            @VoucherID = VoucherID,
            @Status = Status,
            @StoreName = FromStoreName,
            @SupplierCode = SupplierCode
        FROM dbo.POS_InventoryVoucherHD WITH (UPDLOCK, HOLDLOCK)
        WHERE VoucherType = 'DAMAGE'
          AND FromStoreCode = @FromStoreCode
          AND VoucherNo = @VoucherNo;

        IF @VoucherID IS NULL
            THROW 52052, 'Damage Voucher not found for selected Store.', 1;
        IF @Status = 'CANCELLED'
            THROW 52053, 'Damage Voucher is already cancelled.', 1;

        INSERT INTO dbo.POS_InventoryVoucherHD_LOG
        (
            LogAction, LoggedBy, LoggedDate,
            VoucherID, VoucherNo, VoucherType, VoucherDate, FinancialYear,
            FromStoreCode, FromStoreName, ToStoreCode, ToStoreName,
            SupplierCode, NetCost, NetSale, Remarks, IsChecked, Status,
            CreatedBy, CreatedDate, ModifiedBy, ModifiedDate, EditCount,
            CancelledBy, CancelledDate, CancelReason
        )
        SELECT
            'CANCEL_BEFORE', @UserName, @Now,
            VoucherID, VoucherNo, VoucherType, VoucherDate, FinancialYear,
            FromStoreCode, FromStoreName, ToStoreCode, ToStoreName,
            SupplierCode, NetCost, NetSale, Remarks, IsChecked, Status,
            CreatedBy, CreatedDate, ModifiedBy, ModifiedDate, EditCount,
            CancelledBy, CancelledDate, CancelReason
        FROM dbo.POS_InventoryVoucherHD
        WHERE VoucherID = @VoucherID;

        INSERT INTO dbo.POS_InventoryVoucherDTL_LOG
        (
            LogAction, LoggedBy, LoggedDate,
            VoucherDTLID, VoucherID, SNo, ProductNo, Barcode, ItemName,
            Uomid, UomName, Qty, Packing, UnitCost, UnitPrice,
            TotalCost, TotalSale, SupplierCode, SupplierName, LineRemarks
        )
        SELECT
            'CANCEL_BEFORE', @UserName, @Now,
            VoucherDTLID, VoucherID, SNo, ProductNo, Barcode, ItemName,
            Uomid, UomName, Qty, Packing, UnitCost, UnitPrice,
            TotalCost, TotalSale, SupplierCode, SupplierName, LineRemarks
        FROM dbo.POS_InventoryVoucherDTL
        WHERE VoucherID = @VoucherID;

        INSERT INTO dbo.POS_Stock
        (
            Doctype, ItemCode, InvoiceNo, Tran_Date, uomid,
            Purcchase, freeqty, PurchaseReturn, Sales, SalesReturn,
            StockQty, Inventory, Store_Code, Store_Name
        )
        SELECT
            'DAMAGE_CANCEL', d.Barcode, @VoucherNo,
            CONVERT(NVARCHAR(15), @Now, 23), d.Uomid,
            0, 0, 0, 0, 0,
            d.Qty, d.Qty, @FromStoreCode, @StoreName
        FROM dbo.POS_InventoryVoucherDTL d
        WHERE d.VoucherID = @VoucherID;

        INSERT INTO dbo.POS_InventoryTranLog
        (
            VoucherID, VoucherNo, VoucherType, TranDate,
            StoreCode, RefStoreCode, SupplierCode, ItemCode, Uomid,
            Direction, QtyIn, QtyOut, BalanceQty, Remarks,
            IsReversal, ReverseOfLogID, CreatedBy, CreatedDate
        )
        SELECT
            @VoucherID, @VoucherNo, 'DAMAGE', @Now,
            @FromStoreCode, NULL, @SupplierCode, d.Barcode, d.Uomid,
            'IN', d.Qty, 0,
            ISNULL((SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)))
                    FROM dbo.POS_Stock s
                    WHERE s.Store_Code = @FromStoreCode
                      AND LTRIM(RTRIM(s.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                      AND s.uomid = d.Uomid), 0),
            COALESCE(@Remarks, 'DAMAGE CANCEL'), 1,
            (
                SELECT TOP 1 l.LogID
                FROM dbo.POS_InventoryTranLog l
                WHERE l.VoucherID = @VoucherID
                  AND l.Direction = 'OUT'
                  AND ISNULL(l.IsReversal, 0) = 0
                  AND LTRIM(RTRIM(l.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                  AND l.Uomid = d.Uomid
                  AND NOT EXISTS
                  (
                      SELECT 1 FROM dbo.POS_InventoryTranLog r
                      WHERE r.ReverseOfLogID = l.LogID
                        AND ISNULL(r.IsReversal, 0) = 1
                  )
                ORDER BY l.LogID DESC
            ),
            @UserName, @Now
        FROM dbo.POS_InventoryVoucherDTL d
        WHERE d.VoucherID = @VoucherID;

        UPDATE dbo.POS_InventoryVoucherHD
        SET Status = 'CANCELLED',
            CancelledBy = @UserName,
            CancelledDate = @Now,
            CancelReason = @Remarks,
            ModifiedBy = @UserName,
            ModifiedDate = @Now
        WHERE VoucherID = @VoucherID;

        COMMIT TRANSACTION;

        SELECT
            1 AS Success,
            @VoucherID AS VoucherID,
            @VoucherNo AS VoucherNo,
            CAST('DAMAGE' AS NVARCHAR(20)) AS VoucherType,
            'Damage Voucher cancelled and stock restored successfully.' AS Message;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

/* Verification */
SELECT name, type_desc
FROM sys.objects
WHERE name IN
(
    'sp_POS_GetNextDamageVoucherNo',
    'sp_POS_SaveDamageVoucher',
    'sp_POS_CancelDamageVoucher'
)
ORDER BY name;
GO
