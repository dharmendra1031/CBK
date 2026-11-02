USE [POSDBM];
GO

/*
    TRANSFER VOUCHER - STORE-WISE NUMBERING + SAFE SAVE/EDIT/CANCEL

    Run once before using the updated Transfer Voucher screen.

    Result:
    - Voucher No starts from 1 independently for every From Store.
    - Same Voucher No may exist in different stores, but never twice in one store.
    - Save/Edit/Cancel, stock ledger and inventory transaction log stay in one SQL transaction.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID('dbo.POS_InventoryVoucherHD', 'U') IS NULL
    THROW 53000, 'POS_InventoryVoucherHD is missing.', 1;
GO
IF OBJECT_ID('dbo.POS_InventoryVoucherDTL', 'U') IS NULL
    THROW 53001, 'POS_InventoryVoucherDTL is missing.', 1;
GO
IF OBJECT_ID('dbo.POS_Stock', 'U') IS NULL
    THROW 53002, 'POS_Stock is missing.', 1;
GO
IF OBJECT_ID('dbo.POS_Stores_definition', 'U') IS NULL
    THROW 53003, 'POS_Stores_definition is missing.', 1;
GO
IF OBJECT_ID('dbo.POS_InventoryTranLog', 'U') IS NULL
    THROW 53004, 'POS_InventoryTranLog is missing.', 1;
GO
IF OBJECT_ID('dbo.POS_InventoryVoucherHD_LOG', 'U') IS NULL
    THROW 53005, 'POS_InventoryVoucherHD_LOG is missing.', 1;
GO
IF OBJECT_ID('dbo.POS_InventoryVoucherDTL_LOG', 'U') IS NULL
    THROW 53006, 'POS_InventoryVoucherDTL_LOG is missing.', 1;
GO
IF TYPE_ID('dbo.POS_InventoryVoucherItemType') IS NULL
    THROW 53007, 'POS_InventoryVoucherItemType is missing.', 1;
GO
IF COL_LENGTH('dbo.POS_Stock', 'Store_Code') IS NULL OR COL_LENGTH('dbo.POS_Stock', 'Store_Name') IS NULL
    THROW 53008, 'POS_Stock store columns are missing.', 1;
GO

/* Existing data must already be unique inside each From Store. */
IF EXISTS
(
    SELECT FromStoreCode, VoucherNo
    FROM dbo.POS_InventoryVoucherHD
    WHERE VoucherType = 'TRANSFER'
      AND FromStoreCode IS NOT NULL
    GROUP BY FromStoreCode, VoucherNo
    HAVING COUNT(*) > 1
)
    THROW 53009, 'Duplicate TRANSFER VoucherNo exists inside the same From Store. Fix it before running this script.', 1;
GO

/* Drop the old generic VoucherType + VoucherNo unique key, if it still exists. */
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

IF EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.POS_InventoryVoucherHD')
      AND name = 'UX_POS_InventoryVoucherHD_TransferNo'
)
    DROP INDEX UX_POS_InventoryVoucherHD_TransferNo ON dbo.POS_InventoryVoucherHD;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.POS_InventoryVoucherHD')
      AND name = 'UX_POS_InventoryVoucherHD_TransferStoreNo'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_POS_InventoryVoucherHD_TransferStoreNo
        ON dbo.POS_InventoryVoucherHD(FromStoreCode, VoucherNo)
        WHERE VoucherType = N'TRANSFER' AND FromStoreCode IS NOT NULL;
END
GO

/* Preserve unique numbering rules for the other voucher types. */
IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.POS_InventoryVoucherHD')
      AND name = 'UX_POS_InventoryVoucherHD_DamageStoreNo'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_POS_InventoryVoucherHD_DamageStoreNo
        ON dbo.POS_InventoryVoucherHD(FromStoreCode, VoucherNo)
        WHERE VoucherType = N'DAMAGE' AND FromStoreCode IS NOT NULL;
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

CREATE OR ALTER PROCEDURE dbo.sp_POS_GetNextTransferVoucherNoStoreWise
(
    @FromStoreCode NVARCHAR(20)
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @FromStoreCode = NULLIF(LTRIM(RTRIM(ISNULL(@FromStoreCode, ''))), '');

    IF @FromStoreCode IS NULL
        THROW 53010, 'From Store Code is required.', 1;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.POS_Stores_definition
        WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode
    )
        THROW 53011, 'Invalid From Store Code.', 1;

    SELECT ISNULL(MAX(VoucherNo), 0) + 1 AS VoucherNo
    FROM dbo.POS_InventoryVoucherHD
    WHERE VoucherType = 'TRANSFER'
      AND FromStoreCode = @FromStoreCode;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_POS_SaveTransferVoucherStoreWise
(
    @TransType          NVARCHAR(10),
    @VoucherNo          INT = NULL,
    @VoucherDate        DATETIME,
    @FinancialYear      NVARCHAR(20) = NULL,
    @FromStoreCode      NVARCHAR(20),
    @ToStoreCode        NVARCHAR(20),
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
    SET @ToStoreCode = NULLIF(LTRIM(RTRIM(ISNULL(@ToStoreCode, ''))), '');
    SET @Remarks = NULLIF(LTRIM(RTRIM(ISNULL(@Remarks, ''))), '');
    SET @UserName = NULLIF(LTRIM(RTRIM(ISNULL(@UserName, ''))), '');

    IF @TransType NOT IN ('NEW', 'EDIT')
        THROW 53020, 'TransType must be NEW or EDIT.', 1;
    IF @FromStoreCode IS NULL
        THROW 53021, 'From Store is required.', 1;
    IF @ToStoreCode IS NULL
        THROW 53022, 'To Store is required.', 1;
    IF @FromStoreCode = @ToStoreCode
        THROW 53023, 'From Store and To Store cannot be same.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.POS_Stores_definition WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode)
        THROW 53024, 'Invalid From Store Code.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.POS_Stores_definition WHERE LTRIM(RTRIM(Store_Code)) = @ToStoreCode)
        THROW 53025, 'Invalid To Store Code.', 1;
    IF @VoucherDate IS NULL
        THROW 53026, 'Transaction Date is required.', 1;
    IF CONVERT(DATE, @VoucherDate) > CONVERT(DATE, GETDATE())
        THROW 53027, 'Future Transaction Date is not allowed.', 1;
    IF ISNULL(@IsChecked, 0) = 0
        THROW 53028, 'Checked confirmation is required.', 1;
    IF NOT EXISTS (SELECT 1 FROM @Items)
        THROW 53029, 'At least one item is required.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM @Items
        WHERE NULLIF(LTRIM(RTRIM(ProductNo)), '') IS NULL
           OR NULLIF(LTRIM(RTRIM(Barcode)), '') IS NULL
           OR Uomid <= 0
           OR Qty <= 0
    )
        THROW 53030, 'Product, Barcode, UOM and positive Qty are required for every row.', 1;

    IF EXISTS
    (
        SELECT LTRIM(RTRIM(ProductNo)), LTRIM(RTRIM(Barcode)), Uomid
        FROM @Items
        GROUP BY LTRIM(RTRIM(ProductNo)), LTRIM(RTRIM(Barcode)), Uomid
        HAVING COUNT(*) > 1
    )
        THROW 53031, 'Duplicate Product/Barcode/UOM is not allowed.', 1;

    IF EXISTS
    (
        SELECT LTRIM(RTRIM(Barcode)), Uomid
        FROM @Items
        GROUP BY LTRIM(RTRIM(Barcode)), Uomid
        HAVING COUNT(*) > 1
    )
        THROW 53032, 'Duplicate Barcode/UOM stock row is not allowed.', 1;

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
        THROW 53033, 'Invalid Product/Barcode/UOM mapping found.', 1;

    DECLARE
        @Now DATETIME = GETDATE(),
        @VoucherID INT = NULL,
        @FinalVoucherNo INT = NULL,
        @FromStoreName NVARCHAR(150),
        @ToStoreName NVARCHAR(150),
        @OldToStoreCode NVARCHAR(20),
        @OldToStoreName NVARCHAR(150),
        @ExistingStatus NVARCHAR(20),
        @NetCost DECIMAL(18,3),
        @NetSale DECIMAL(18,3);

    SELECT TOP 1 @FromStoreName = Store_Name
    FROM dbo.POS_Stores_definition
    WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode;

    SELECT TOP 1 @ToStoreName = Store_Name
    FROM dbo.POS_Stores_definition
    WHERE LTRIM(RTRIM(Store_Code)) = @ToStoreCode;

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
                THROW 53034, 'Voucher No is required for edit.', 1;

            SELECT TOP 1
                @VoucherID = VoucherID,
                @FinalVoucherNo = VoucherNo,
                @ExistingStatus = Status,
                @OldToStoreCode = ToStoreCode,
                @OldToStoreName = ToStoreName
            FROM dbo.POS_InventoryVoucherHD WITH (UPDLOCK, HOLDLOCK)
            WHERE VoucherType = 'TRANSFER'
              AND FromStoreCode = @FromStoreCode
              AND VoucherNo = @VoucherNo;

            IF @VoucherID IS NULL
                THROW 53035, 'Transfer Voucher not found for selected From Store.', 1;
            IF @ExistingStatus = 'CANCELLED'
                THROW 53036, 'Cancelled Transfer Voucher cannot be edited.', 1;
            IF ISNULL(@OldToStoreCode, '') <> @ToStoreCode
                THROW 53037, 'From/To Store cannot be changed during edit.', 1;

            /* The destination must still contain the old transferred stock before edit reversal. */
            IF EXISTS
            (
                SELECT 1
                FROM dbo.POS_InventoryVoucherDTL d
                OUTER APPLY
                (
                    SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0))) AS BalanceQty
                    FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                    WHERE s.Store_Code = @OldToStoreCode
                      AND LTRIM(RTRIM(s.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                      AND s.uomid = d.Uomid
                ) b
                WHERE d.VoucherID = @VoucherID
                  AND ISNULL(b.BalanceQty, 0) < d.Qty
            )
                THROW 53038, 'Transfer cannot be edited because destination stock has already been consumed.', 1;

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

            /* Reverse old transfer: restore From Store, remove from To Store. */
            INSERT INTO dbo.POS_Stock
            (
                Doctype, ItemCode, InvoiceNo, Tran_Date, uomid,
                Purcchase, freeqty, PurchaseReturn, Sales, SalesReturn,
                StockQty, Inventory, Store_Code, Store_Name
            )
            SELECT
                'TRANSFER_EDIT_REV_IN', d.Barcode, @FinalVoucherNo,
                CONVERT(NVARCHAR(15), @Now, 23), d.Uomid,
                0, 0, 0, 0, 0,
                d.Qty, d.Qty, @FromStoreCode, @FromStoreName
            FROM dbo.POS_InventoryVoucherDTL d
            WHERE d.VoucherID = @VoucherID;

            INSERT INTO dbo.POS_Stock
            (
                Doctype, ItemCode, InvoiceNo, Tran_Date, uomid,
                Purcchase, freeqty, PurchaseReturn, Sales, SalesReturn,
                StockQty, Inventory, Store_Code, Store_Name
            )
            SELECT
                'TRANSFER_EDIT_REV_OUT', d.Barcode, @FinalVoucherNo,
                CONVERT(NVARCHAR(15), @Now, 23), d.Uomid,
                0, 0, 0, 0, 0,
                -d.Qty, -d.Qty, @OldToStoreCode, @OldToStoreName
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
                @VoucherID, @FinalVoucherNo, 'TRANSFER', @Now,
                @FromStoreCode, @OldToStoreCode, d.SupplierCode, d.Barcode, d.Uomid,
                'IN', d.Qty, 0,
                ISNULL((SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)))
                        FROM dbo.POS_Stock s
                        WHERE s.Store_Code = @FromStoreCode
                          AND LTRIM(RTRIM(s.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                          AND s.uomid = d.Uomid), 0),
                'TRANSFER EDIT REVERSAL', 1,
                (
                    SELECT TOP 1 l.LogID
                    FROM dbo.POS_InventoryTranLog l
                    WHERE l.VoucherID = @VoucherID
                      AND l.StoreCode = @FromStoreCode
                      AND l.Direction = 'OUT'
                      AND ISNULL(l.IsReversal, 0) = 0
                      AND LTRIM(RTRIM(l.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                      AND l.Uomid = d.Uomid
                    ORDER BY l.LogID DESC
                ),
                @UserName, @Now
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
                @VoucherID, @FinalVoucherNo, 'TRANSFER', @Now,
                @OldToStoreCode, @FromStoreCode, d.SupplierCode, d.Barcode, d.Uomid,
                'OUT', 0, d.Qty,
                ISNULL((SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)))
                        FROM dbo.POS_Stock s
                        WHERE s.Store_Code = @OldToStoreCode
                          AND LTRIM(RTRIM(s.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                          AND s.uomid = d.Uomid), 0),
                'TRANSFER EDIT REVERSAL', 1,
                (
                    SELECT TOP 1 l.LogID
                    FROM dbo.POS_InventoryTranLog l
                    WHERE l.VoucherID = @VoucherID
                      AND l.StoreCode = @OldToStoreCode
                      AND l.Direction = 'IN'
                      AND ISNULL(l.IsReversal, 0) = 0
                      AND LTRIM(RTRIM(l.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                      AND l.Uomid = d.Uomid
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
            WHERE VoucherType = 'TRANSFER'
              AND FromStoreCode = @FromStoreCode;
        END;

        /* Validate available stock after any old edit quantity has been restored. */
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
            THROW 53039, 'Insufficient stock in selected From Store for one or more items.', 1;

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
                SupplierCode, NetCost, NetSale, Remarks, IsChecked, Status,
                CreatedBy, CreatedDate
            )
            VALUES
            (
                @FinalVoucherNo, 'TRANSFER', @VoucherDate, @FinancialYear,
                @FromStoreCode, @FromStoreName, @ToStoreCode, @ToStoreName,
                NULL, @NetCost, @NetSale, @Remarks, @IsChecked, 'POSTED',
                @UserName, @Now
            );

            SET @VoucherID = SCOPE_IDENTITY();
        END
        ELSE
        BEGIN
            UPDATE dbo.POS_InventoryVoucherHD
            SET VoucherDate = @VoucherDate,
                FinancialYear = @FinancialYear,
                FromStoreName = @FromStoreName,
                ToStoreName = @ToStoreName,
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

        /* Apply current transfer movement. */
        INSERT INTO dbo.POS_Stock
        (
            Doctype, ItemCode, InvoiceNo, Tran_Date, uomid,
            Purcchase, freeqty, PurchaseReturn, Sales, SalesReturn,
            StockQty, Inventory, Store_Code, Store_Name
        )
        SELECT
            'TRANSFER_OUT', Barcode, @FinalVoucherNo,
            CONVERT(NVARCHAR(15), @VoucherDate, 23), Uomid,
            0, 0, 0, 0, 0,
            -Qty, -Qty, @FromStoreCode, @FromStoreName
        FROM #Lines;

        INSERT INTO dbo.POS_Stock
        (
            Doctype, ItemCode, InvoiceNo, Tran_Date, uomid,
            Purcchase, freeqty, PurchaseReturn, Sales, SalesReturn,
            StockQty, Inventory, Store_Code, Store_Name
        )
        SELECT
            'TRANSFER_IN', Barcode, @FinalVoucherNo,
            CONVERT(NVARCHAR(15), @VoucherDate, 23), Uomid,
            0, 0, 0, 0, 0,
            Qty, Qty, @ToStoreCode, @ToStoreName
        FROM #Lines;

        INSERT INTO dbo.POS_InventoryTranLog
        (
            VoucherID, VoucherNo, VoucherType, TranDate,
            StoreCode, RefStoreCode, SupplierCode, ItemCode, Uomid,
            Direction, QtyIn, QtyOut, BalanceQty, Remarks,
            IsReversal, ReverseOfLogID, CreatedBy, CreatedDate
        )
        SELECT
            @VoucherID, @FinalVoucherNo, 'TRANSFER', @VoucherDate,
            @FromStoreCode, @ToStoreCode, l.SupplierCode, l.Barcode, l.Uomid,
            'OUT', 0, l.Qty,
            ISNULL((SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)))
                    FROM dbo.POS_Stock s
                    WHERE s.Store_Code = @FromStoreCode
                      AND LTRIM(RTRIM(s.ItemCode)) = l.Barcode
                      AND s.uomid = l.Uomid), 0),
            @Remarks, 0, NULL, @UserName, @Now
        FROM #Lines l;

        INSERT INTO dbo.POS_InventoryTranLog
        (
            VoucherID, VoucherNo, VoucherType, TranDate,
            StoreCode, RefStoreCode, SupplierCode, ItemCode, Uomid,
            Direction, QtyIn, QtyOut, BalanceQty, Remarks,
            IsReversal, ReverseOfLogID, CreatedBy, CreatedDate
        )
        SELECT
            @VoucherID, @FinalVoucherNo, 'TRANSFER', @VoucherDate,
            @ToStoreCode, @FromStoreCode, l.SupplierCode, l.Barcode, l.Uomid,
            'IN', l.Qty, 0,
            ISNULL((SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)))
                    FROM dbo.POS_Stock s
                    WHERE s.Store_Code = @ToStoreCode
                      AND LTRIM(RTRIM(s.ItemCode)) = l.Barcode
                      AND s.uomid = l.Uomid), 0),
            @Remarks, 0, NULL, @UserName, @Now
        FROM #Lines l;

        COMMIT TRANSACTION;

        SELECT
            1 AS Success,
            @VoucherID AS VoucherID,
            @FinalVoucherNo AS VoucherNo,
            CAST('TRANSFER' AS NVARCHAR(20)) AS VoucherType,
            CASE WHEN @TransType = 'EDIT'
                 THEN 'Transfer Voucher updated successfully.'
                 ELSE 'Transfer Voucher saved successfully.' END AS Message;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

CREATE OR ALTER PROCEDURE dbo.sp_POS_CancelTransferVoucherStoreWise
(
    @VoucherNo      INT,
    @FromStoreCode  NVARCHAR(20),
    @ToStoreCode    NVARCHAR(20),
    @UserName       NVARCHAR(50) = NULL,
    @Remarks        NVARCHAR(300) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @FromStoreCode = NULLIF(LTRIM(RTRIM(ISNULL(@FromStoreCode, ''))), '');
    SET @ToStoreCode = NULLIF(LTRIM(RTRIM(ISNULL(@ToStoreCode, ''))), '');
    SET @UserName = NULLIF(LTRIM(RTRIM(ISNULL(@UserName, ''))), '');
    SET @Remarks = NULLIF(LTRIM(RTRIM(ISNULL(@Remarks, ''))), '');

    IF ISNULL(@VoucherNo, 0) <= 0
        THROW 53050, 'Voucher No is required.', 1;
    IF @FromStoreCode IS NULL OR @ToStoreCode IS NULL
        THROW 53051, 'From Store and To Store are required.', 1;

    DECLARE
        @VoucherID INT,
        @Status NVARCHAR(20),
        @StoredToStoreCode NVARCHAR(20),
        @FromStoreName NVARCHAR(150),
        @ToStoreName NVARCHAR(150),
        @Now DATETIME = GETDATE();

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT TOP 1
            @VoucherID = VoucherID,
            @Status = Status,
            @StoredToStoreCode = ToStoreCode,
            @FromStoreName = FromStoreName,
            @ToStoreName = ToStoreName
        FROM dbo.POS_InventoryVoucherHD WITH (UPDLOCK, HOLDLOCK)
        WHERE VoucherType = 'TRANSFER'
          AND FromStoreCode = @FromStoreCode
          AND VoucherNo = @VoucherNo;

        IF @VoucherID IS NULL
            THROW 53052, 'Transfer Voucher not found for selected From Store.', 1;
        IF @Status = 'CANCELLED'
            THROW 53053, 'Transfer Voucher is already cancelled.', 1;
        IF ISNULL(@StoredToStoreCode, '') <> @ToStoreCode
            THROW 53054, 'To Store does not match the saved Transfer Voucher.', 1;

        /* Do not make destination stock negative while cancelling. */
        IF EXISTS
        (
            SELECT 1
            FROM dbo.POS_InventoryVoucherDTL d
            OUTER APPLY
            (
                SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0))) AS BalanceQty
                FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                WHERE s.Store_Code = @ToStoreCode
                  AND LTRIM(RTRIM(s.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                  AND s.uomid = d.Uomid
            ) b
            WHERE d.VoucherID = @VoucherID
              AND ISNULL(b.BalanceQty, 0) < d.Qty
        )
            THROW 53055, 'Transfer cannot be cancelled because destination stock has already been consumed.', 1;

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
            'TRANSFER_CANCEL_IN', d.Barcode, @VoucherNo,
            CONVERT(NVARCHAR(15), @Now, 23), d.Uomid,
            0, 0, 0, 0, 0,
            d.Qty, d.Qty, @FromStoreCode, @FromStoreName
        FROM dbo.POS_InventoryVoucherDTL d
        WHERE d.VoucherID = @VoucherID;

        INSERT INTO dbo.POS_Stock
        (
            Doctype, ItemCode, InvoiceNo, Tran_Date, uomid,
            Purcchase, freeqty, PurchaseReturn, Sales, SalesReturn,
            StockQty, Inventory, Store_Code, Store_Name
        )
        SELECT
            'TRANSFER_CANCEL_OUT', d.Barcode, @VoucherNo,
            CONVERT(NVARCHAR(15), @Now, 23), d.Uomid,
            0, 0, 0, 0, 0,
            -d.Qty, -d.Qty, @ToStoreCode, @ToStoreName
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
            @VoucherID, @VoucherNo, 'TRANSFER', @Now,
            @FromStoreCode, @ToStoreCode, d.SupplierCode, d.Barcode, d.Uomid,
            'IN', d.Qty, 0,
            ISNULL((SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)))
                    FROM dbo.POS_Stock s
                    WHERE s.Store_Code = @FromStoreCode
                      AND LTRIM(RTRIM(s.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                      AND s.uomid = d.Uomid), 0),
            COALESCE(@Remarks, 'TRANSFER CANCEL'), 1,
            (
                SELECT TOP 1 l.LogID
                FROM dbo.POS_InventoryTranLog l
                WHERE l.VoucherID = @VoucherID
                  AND l.StoreCode = @FromStoreCode
                  AND l.Direction = 'OUT'
                  AND ISNULL(l.IsReversal, 0) = 0
                  AND LTRIM(RTRIM(l.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                  AND l.Uomid = d.Uomid
                ORDER BY l.LogID DESC
            ),
            @UserName, @Now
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
            @VoucherID, @VoucherNo, 'TRANSFER', @Now,
            @ToStoreCode, @FromStoreCode, d.SupplierCode, d.Barcode, d.Uomid,
            'OUT', 0, d.Qty,
            ISNULL((SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)))
                    FROM dbo.POS_Stock s
                    WHERE s.Store_Code = @ToStoreCode
                      AND LTRIM(RTRIM(s.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                      AND s.uomid = d.Uomid), 0),
            COALESCE(@Remarks, 'TRANSFER CANCEL'), 1,
            (
                SELECT TOP 1 l.LogID
                FROM dbo.POS_InventoryTranLog l
                WHERE l.VoucherID = @VoucherID
                  AND l.StoreCode = @ToStoreCode
                  AND l.Direction = 'IN'
                  AND ISNULL(l.IsReversal, 0) = 0
                  AND LTRIM(RTRIM(l.ItemCode)) = LTRIM(RTRIM(d.Barcode))
                  AND l.Uomid = d.Uomid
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
            CAST('TRANSFER' AS NVARCHAR(20)) AS VoucherType,
            'Transfer Voucher cancelled and stock restored successfully.' AS Message;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

SELECT name, type_desc
FROM sys.objects
WHERE name IN
(
    'sp_POS_GetNextTransferVoucherNoStoreWise',
    'sp_POS_SaveTransferVoucherStoreWise',
    'sp_POS_CancelTransferVoucherStoreWise'
)
ORDER BY name;
GO
