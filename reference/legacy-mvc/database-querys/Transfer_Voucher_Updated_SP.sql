USE [POSDBM]
GO

/* =============================================================
   SAFE LINK COLUMNS FOR STORE-WISE TRANSFER STOCK ROWS
   - Existing rows remain compatible.
   - New rows get exact source/destination linkage.
   ============================================================= */
IF COL_LENGTH('dbo.POS_Stock', 'Ref_Store_Code') IS NULL
    ALTER TABLE dbo.POS_Stock ADD Ref_Store_Code NVARCHAR(20) NULL;
GO

IF COL_LENGTH('dbo.POS_Stock', 'Tran_No') IS NULL
    ALTER TABLE dbo.POS_Stock ADD Tran_No NVARCHAR(30) NULL;
GO

/* =============================================================
   SAVE / EDIT TRANSFER VOUCHER - STORE WISE

   NEW:
     HD insert
     DTL insert
     From Store TRANSFER_OUT
     To Store   TRANSFER_IN

   EDIT:
     Old HD -> HD_LOG
     Old DTL -> DTL_LOG
     Exact old active TRANSFER_OUT / TRANSFER_IN physically delete
     Old DTL physically delete
     Existing HD update (same VoucherID / VoucherNo)
     Fresh DTL insert
     Fresh TRANSFER_OUT / TRANSFER_IN insert

   POS_InventoryTranLog is intentionally not used.
   ============================================================= */
ALTER PROCEDURE [dbo].[sp_POS_SaveTransferVoucherStoreWise]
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
    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.POS_Stores_definition
        WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode
    )
        THROW 53024, 'Invalid From Store Code.', 1;
    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.POS_Stores_definition
        WHERE LTRIM(RTRIM(Store_Code)) = @ToStoreCode
    )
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

    SELECT TOP (1) @FromStoreName = Store_Name
    FROM dbo.POS_Stores_definition
    WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode;

    SELECT TOP (1) @ToStoreName = Store_Name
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

            SELECT TOP (1)
                @VoucherID = VoucherID,
                @FinalVoucherNo = VoucherNo,
                @ExistingStatus = Status,
                @OldToStoreCode = LTRIM(RTRIM(ToStoreCode)),
                @OldToStoreName = ToStoreName
            FROM dbo.POS_InventoryVoucherHD WITH (UPDLOCK, HOLDLOCK)
            WHERE VoucherType = 'TRANSFER'
              AND LTRIM(RTRIM(FromStoreCode)) = @FromStoreCode
              AND VoucherNo = @VoucherNo;

            IF @VoucherID IS NULL
                THROW 53035, 'Transfer Voucher not found for selected From Store.', 1;
            IF UPPER(LTRIM(RTRIM(ISNULL(@ExistingStatus, '')))) = 'CANCELLED'
                THROW 53036, 'Cancelled Transfer Voucher cannot be edited.', 1;
            IF ISNULL(@OldToStoreCode, '') <> @ToStoreCode
                THROW 53037, 'From/To Store cannot be changed during edit.', 1;
            IF NOT EXISTS
            (
                SELECT 1
                FROM dbo.POS_InventoryVoucherDTL
                WHERE VoucherID = @VoucherID
            )
                THROW 53038, 'Transfer Voucher has no saved item details.', 1;

            /* Keep a locked copy of the exact old lines before deleting anything. */
            SELECT
                ROW_NUMBER() OVER (ORDER BY d.VoucherDTLID) AS RowNo,
                d.VoucherDTLID,
                LTRIM(RTRIM(d.ProductNo)) AS ProductNo,
                LTRIM(RTRIM(d.Barcode)) AS Barcode,
                d.Uomid,
                CAST(d.Qty AS DECIMAL(18,3)) AS Qty
            INTO #OldLines
            FROM dbo.POS_InventoryVoucherDTL d WITH (UPDLOCK, HOLDLOCK)
            WHERE d.VoucherID = @VoucherID;

            /*
               Before deleting the old To-Store IN row, verify the final edited
               destination balance:
                   Current To balance - old Qty + edited Qty >= 0
            */
            IF EXISTS
            (
                SELECT 1
                FROM
                (
                    SELECT Barcode, Uomid, SUM(Qty) AS OldQty
                    FROM #OldLines
                    GROUP BY Barcode, Uomid
                ) oldLine
                OUTER APPLY
                (
                    SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0))) AS CurrentBalance
                    FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                    WHERE LTRIM(RTRIM(s.Store_Code)) = @OldToStoreCode
                      AND LTRIM(RTRIM(s.ItemCode)) = oldLine.Barcode
                      AND s.uomid = oldLine.Uomid
                ) b
                OUTER APPLY
                (
                    SELECT SUM(newLine.Qty) AS NewQty
                    FROM #Lines newLine
                    WHERE newLine.Barcode = oldLine.Barcode
                      AND newLine.Uomid = oldLine.Uomid
                ) n
                WHERE ISNULL(b.CurrentBalance, 0)
                      - oldLine.OldQty
                      + ISNULL(n.NewQty, 0) < 0
            )
                THROW 53039, 'Transfer cannot be edited because destination stock has already been consumed.', 1;

            /* Audit copy of the old header. */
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

            /* Audit copy of the old details. */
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

            /*
               Physically delete exactly one current active OUT and one current
               active IN stock row for every old voucher line.

               New rows use Tran_No + Ref_Store_Code for exact store-wise linking.
               Old rows are still matched by voucher/store/item/UOM/Qty.
            */
            DECLARE
                @RowNo INT = 1,
                @MaxRowNo INT,
                @OldBarcode NVARCHAR(20),
                @OldUomid INT,
                @OldQty DECIMAL(18,3),
                @DeletedRows INT;

            SELECT @MaxRowNo = MAX(RowNo) FROM #OldLines;

            WHILE @RowNo <= ISNULL(@MaxRowNo, 0)
            BEGIN
                SELECT
                    @OldBarcode = Barcode,
                    @OldUomid = Uomid,
                    @OldQty = Qty
                FROM #OldLines
                WHERE RowNo = @RowNo;

                ;WITH PickFromRow AS
                (
                    SELECT TOP (1) s.*
                    FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                    WHERE s.Doctype = 'TRANSFER_OUT'
                      AND TRY_CONVERT(INT, s.InvoiceNo) = @FinalVoucherNo
                      AND LTRIM(RTRIM(s.Store_Code)) = @FromStoreCode
                      AND LTRIM(RTRIM(s.ItemCode)) = @OldBarcode
                      AND s.uomid = @OldUomid
                      AND ABS(TRY_CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)) + @OldQty) < 0.0005
                    ORDER BY
                        CASE
                            WHEN LTRIM(RTRIM(ISNULL(s.Tran_No, ''))) = CONVERT(NVARCHAR(30), @FinalVoucherNo)
                             AND LTRIM(RTRIM(ISNULL(s.Ref_Store_Code, ''))) = @OldToStoreCode
                            THEN 0 ELSE 1
                        END
                )
                DELETE FROM PickFromRow;

                SET @DeletedRows = @@ROWCOUNT;
                IF @DeletedRows <> 1
                    THROW 53040, 'Old From Store TRANSFER_OUT stock row was not found exactly. Edit stopped.', 1;

                ;WITH PickToRow AS
                (
                    SELECT TOP (1) s.*
                    FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                    WHERE s.Doctype = 'TRANSFER_IN'
                      AND TRY_CONVERT(INT, s.InvoiceNo) = @FinalVoucherNo
                      AND LTRIM(RTRIM(s.Store_Code)) = @OldToStoreCode
                      AND LTRIM(RTRIM(s.ItemCode)) = @OldBarcode
                      AND s.uomid = @OldUomid
                      AND ABS(TRY_CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)) - @OldQty) < 0.0005
                    ORDER BY
                        CASE
                            WHEN LTRIM(RTRIM(ISNULL(s.Tran_No, ''))) = CONVERT(NVARCHAR(30), @FinalVoucherNo)
                             AND LTRIM(RTRIM(ISNULL(s.Ref_Store_Code, ''))) = @FromStoreCode
                            THEN 0 ELSE 1
                        END
                )
                DELETE FROM PickToRow;

                SET @DeletedRows = @@ROWCOUNT;
                IF @DeletedRows <> 1
                    THROW 53041, 'Old To Store TRANSFER_IN stock row was not found exactly. Edit stopped.', 1;

                SET @RowNo += 1;
            END;

            DELETE FROM dbo.POS_InventoryVoucherDTL
            WHERE VoucherID = @VoucherID;
        END
        ELSE
        BEGIN
            SELECT @FinalVoucherNo = ISNULL(MAX(VoucherNo), 0) + 1
            FROM dbo.POS_InventoryVoucherHD WITH (UPDLOCK, HOLDLOCK)
            WHERE VoucherType = 'TRANSFER'
              AND LTRIM(RTRIM(FromStoreCode)) = @FromStoreCode;
        END;

        /*
           EDIT mein old TRANSFER_OUT delete ho chuka hai, therefore old quantity
           From Store stock mein restore ho gayi. Ab fresh requested Qty validate hoti hai.
        */
        IF EXISTS
        (
            SELECT 1
            FROM #Lines l
            OUTER APPLY
            (
                SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0))) AS BalanceQty
                FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                WHERE LTRIM(RTRIM(s.Store_Code)) = @FromStoreCode
                  AND LTRIM(RTRIM(s.ItemCode)) = l.Barcode
                  AND s.uomid = l.Uomid
            ) b
            WHERE ISNULL(b.BalanceQty, 0) < l.Qty
        )
            THROW 53042, 'Insufficient stock in selected From Store for one or more items.', 1;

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
            WHERE VoucherID = @VoucherID
              AND VoucherType = 'TRANSFER'
              AND LTRIM(RTRIM(FromStoreCode)) = @FromStoreCode
              AND LTRIM(RTRIM(ToStoreCode)) = @ToStoreCode
              AND VoucherNo = @FinalVoucherNo;

            IF @@ROWCOUNT <> 1
                THROW 53043, 'Transfer header update failed because voucher parameters changed.', 1;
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

        /* Fresh From Store stock movement. */
        INSERT INTO dbo.POS_Stock
        (
            Doctype, ItemCode, InvoiceNo, Tran_Date, uomid,
            Purcchase, freeqty, PurchaseReturn, Sales, SalesReturn,
            StockQty, Inventory, Store_Code, Store_Name,
            Ref_Store_Code, Tran_No
        )
        SELECT
            'TRANSFER_OUT', Barcode, @FinalVoucherNo,
            CONVERT(NVARCHAR(15), @VoucherDate, 23), Uomid,
            0, 0, 0, 0, 0,
            -Qty, -Qty, @FromStoreCode, @FromStoreName,
            @ToStoreCode, CONVERT(NVARCHAR(30), @FinalVoucherNo)
        FROM #Lines;

        /* Fresh To Store stock movement. */
        INSERT INTO dbo.POS_Stock
        (
            Doctype, ItemCode, InvoiceNo, Tran_Date, uomid,
            Purcchase, freeqty, PurchaseReturn, Sales, SalesReturn,
            StockQty, Inventory, Store_Code, Store_Name,
            Ref_Store_Code, Tran_No
        )
        SELECT
            'TRANSFER_IN', Barcode, @FinalVoucherNo,
            CONVERT(NVARCHAR(15), @VoucherDate, 23), Uomid,
            0, 0, 0, 0, 0,
            Qty, Qty, @ToStoreCode, @ToStoreName,
            @FromStoreCode, CONVERT(NVARCHAR(30), @FinalVoucherNo)
        FROM #Lines;

        /* POS_InventoryTranLog is intentionally not inserted or updated. */

        COMMIT TRANSACTION;

        SELECT
            1 AS Success,
            @VoucherID AS VoucherID,
            @FinalVoucherNo AS VoucherNo,
            CAST('TRANSFER' AS NVARCHAR(20)) AS VoucherType,
            CASE
                WHEN @TransType = 'EDIT' THEN 'Transfer Voucher updated successfully.'
                ELSE 'Transfer Voucher saved successfully.'
            END AS Message;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO

/* =============================================================
   CANCEL TRANSFER VOUCHER - STORE WISE

   - Finds exact voucher by TRANSFER + From Store + Voucher No
   - Verifies To Store and POSTED status
   - Verifies destination has enough stock
   - Physically deletes exact active TRANSFER_OUT / TRANSFER_IN rows
   - Keeps HD and DTL
   - Marks header CANCELLED
   - POS_InventoryTranLog is intentionally not used
   ============================================================= */
ALTER PROCEDURE [dbo].[sp_POS_CancelTransferVoucherStoreWise]
(
    @VoucherNo          INT,
    @FromStoreCode      NVARCHAR(20),
    @ToStoreCode        NVARCHAR(20),
    @UserName           NVARCHAR(50) = NULL,
    @Remarks            NVARCHAR(300) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @FromStoreCode = NULLIF(LTRIM(RTRIM(ISNULL(@FromStoreCode, ''))), '');
    SET @ToStoreCode = NULLIF(LTRIM(RTRIM(ISNULL(@ToStoreCode, ''))), '');
    SET @UserName = NULLIF(LTRIM(RTRIM(ISNULL(@UserName, ''))), '');
    SET @Remarks = COALESCE(NULLIF(LTRIM(RTRIM(ISNULL(@Remarks, ''))), ''), 'Transfer Voucher cancelled.');

    IF ISNULL(@VoucherNo, 0) <= 0
        THROW 53100, 'Voucher No is required.', 1;
    IF @FromStoreCode IS NULL
        THROW 53101, 'From Store is required.', 1;
    IF @ToStoreCode IS NULL
        THROW 53102, 'To Store is required.', 1;
    IF @FromStoreCode = @ToStoreCode
        THROW 53103, 'From Store and To Store cannot be same.', 1;
    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.POS_Stores_definition
        WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode
    )
        THROW 53104, 'Invalid From Store Code.', 1;
    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.POS_Stores_definition
        WHERE LTRIM(RTRIM(Store_Code)) = @ToStoreCode
    )
        THROW 53105, 'Invalid To Store Code.', 1;

    DECLARE
        @VoucherID INT = NULL,
        @SavedToStoreCode NVARCHAR(20),
        @Status NVARCHAR(20),
        @Now DATETIME = GETDATE();

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT TOP (1)
            @VoucherID = VoucherID,
            @SavedToStoreCode = LTRIM(RTRIM(ToStoreCode)),
            @Status = UPPER(LTRIM(RTRIM(ISNULL(Status, ''))))
        FROM dbo.POS_InventoryVoucherHD WITH (UPDLOCK, HOLDLOCK)
        WHERE VoucherType = 'TRANSFER'
          AND LTRIM(RTRIM(FromStoreCode)) = @FromStoreCode
          AND VoucherNo = @VoucherNo;

        IF @VoucherID IS NULL
            THROW 53106, 'Transfer Voucher not found for selected From Store.', 1;
        IF @Status = 'CANCELLED'
            THROW 53107, 'Transfer Voucher is already cancelled.', 1;
        IF @Status <> 'POSTED'
            THROW 53108, 'Only POSTED Transfer Voucher can be cancelled.', 1;
        IF ISNULL(@SavedToStoreCode, '') <> @ToStoreCode
            THROW 53109, 'Voucher To Store does not match selected To Store.', 1;
        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.POS_InventoryVoucherDTL
            WHERE VoucherID = @VoucherID
        )
            THROW 53110, 'Transfer Voucher has no saved item details.', 1;

        SELECT
            ROW_NUMBER() OVER (ORDER BY d.VoucherDTLID) AS RowNo,
            LTRIM(RTRIM(d.Barcode)) AS Barcode,
            d.Uomid,
            CAST(d.Qty AS DECIMAL(18,3)) AS Qty
        INTO #CancelLines
        FROM dbo.POS_InventoryVoucherDTL d WITH (UPDLOCK, HOLDLOCK)
        WHERE d.VoucherID = @VoucherID;

        /* Deleting TRANSFER_IN reduces To Store; confirm it cannot go negative. */
        IF EXISTS
        (
            SELECT 1
            FROM
            (
                SELECT Barcode, Uomid, SUM(Qty) AS Qty
                FROM #CancelLines
                GROUP BY Barcode, Uomid
            ) l
            OUTER APPLY
            (
                SELECT SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0))) AS BalanceQty
                FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                WHERE LTRIM(RTRIM(s.Store_Code)) = @ToStoreCode
                  AND LTRIM(RTRIM(s.ItemCode)) = l.Barcode
                  AND s.uomid = l.Uomid
            ) b
            WHERE ISNULL(b.BalanceQty, 0) < l.Qty
        )
            THROW 53111, 'Transfer cannot be cancelled because destination stock has already been consumed.', 1;

        DECLARE
            @RowNo INT = 1,
            @MaxRowNo INT,
            @Barcode NVARCHAR(20),
            @Uomid INT,
            @Qty DECIMAL(18,3),
            @DeletedRows INT;

        SELECT @MaxRowNo = MAX(RowNo) FROM #CancelLines;

        WHILE @RowNo <= ISNULL(@MaxRowNo, 0)
        BEGIN
            SELECT
                @Barcode = Barcode,
                @Uomid = Uomid,
                @Qty = Qty
            FROM #CancelLines
            WHERE RowNo = @RowNo;

            ;WITH PickFromRow AS
            (
                SELECT TOP (1) s.*
                FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                WHERE s.Doctype = 'TRANSFER_OUT'
                  AND TRY_CONVERT(INT, s.InvoiceNo) = @VoucherNo
                  AND LTRIM(RTRIM(s.Store_Code)) = @FromStoreCode
                  AND LTRIM(RTRIM(s.ItemCode)) = @Barcode
                  AND s.uomid = @Uomid
                  AND ABS(TRY_CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)) + @Qty) < 0.0005
                ORDER BY
                    CASE
                        WHEN LTRIM(RTRIM(ISNULL(s.Tran_No, ''))) = CONVERT(NVARCHAR(30), @VoucherNo)
                         AND LTRIM(RTRIM(ISNULL(s.Ref_Store_Code, ''))) = @ToStoreCode
                        THEN 0 ELSE 1
                    END
            )
            DELETE FROM PickFromRow;

            SET @DeletedRows = @@ROWCOUNT;
            IF @DeletedRows <> 1
                THROW 53112, 'From Store TRANSFER_OUT stock row was not found exactly. Cancel stopped.', 1;

            ;WITH PickToRow AS
            (
                SELECT TOP (1) s.*
                FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                WHERE s.Doctype = 'TRANSFER_IN'
                  AND TRY_CONVERT(INT, s.InvoiceNo) = @VoucherNo
                  AND LTRIM(RTRIM(s.Store_Code)) = @ToStoreCode
                  AND LTRIM(RTRIM(s.ItemCode)) = @Barcode
                  AND s.uomid = @Uomid
                  AND ABS(TRY_CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0)) - @Qty) < 0.0005
                ORDER BY
                    CASE
                        WHEN LTRIM(RTRIM(ISNULL(s.Tran_No, ''))) = CONVERT(NVARCHAR(30), @VoucherNo)
                         AND LTRIM(RTRIM(ISNULL(s.Ref_Store_Code, ''))) = @FromStoreCode
                        THEN 0 ELSE 1
                    END
            )
            DELETE FROM PickToRow;

            SET @DeletedRows = @@ROWCOUNT;
            IF @DeletedRows <> 1
                THROW 53113, 'To Store TRANSFER_IN stock row was not found exactly. Cancel stopped.', 1;

            SET @RowNo += 1;
        END;

        UPDATE dbo.POS_InventoryVoucherHD
        SET Status = 'CANCELLED',
            CancelledBy = @UserName,
            CancelledDate = @Now,
            CancelReason = @Remarks,
            ModifiedBy = @UserName,
            ModifiedDate = @Now
        WHERE VoucherID = @VoucherID
          AND VoucherType = 'TRANSFER'
          AND LTRIM(RTRIM(FromStoreCode)) = @FromStoreCode
          AND LTRIM(RTRIM(ToStoreCode)) = @ToStoreCode
          AND VoucherNo = @VoucherNo
          AND UPPER(LTRIM(RTRIM(ISNULL(Status, '')))) = 'POSTED';

        IF @@ROWCOUNT <> 1
            THROW 53114, 'Transfer header cancel update failed because voucher parameters changed.', 1;

        /* HD and DTL are retained. POS_InventoryTranLog is untouched. */

        COMMIT TRANSACTION;

        SELECT
            1 AS Success,
            @VoucherID AS VoucherID,
            @VoucherNo AS VoucherNo,
            CAST('TRANSFER' AS NVARCHAR(20)) AS VoucherType,
            'Transfer Voucher cancelled successfully.' AS Message;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END
GO
