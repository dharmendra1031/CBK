USE [POSDBM]
GO
/****** Object:  StoredProcedure [dbo].[sp_POS_SaveDamageVoucher]    Script Date: 7/25/2026 1:36:58 PM ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/*
    Damage Voucher - multi-store safe supplier handling
    Updated stock flow: physical old DAMAGE_OUT delete on EDIT; no TranLog

    Rules:
    1. Voucher identity is VoucherType + FromStoreCode + VoucherNo.
    2. NEW voucher rows use the current item-master supplier.
    3. EDIT rows already present in the voucher keep the supplier saved in
       POS_InventoryVoucherDTL (header supplier is used only as a fallback
       for legacy blank detail suppliers).
    4. Rows newly added during EDIT use the current item-master supplier.
    5. One Damage Voucher continues to allow only one supplier.
    6. EDIT copies old HD/DTL to LOG tables, physically deletes the
       exact old DAMAGE_OUT rows and old DTL rows, updates the same header,
       then inserts fresh DTL and fresh DAMAGE_OUT rows.
    7. POS_InventoryTranLog is intentionally not used.
*/
ALTER PROCEDURE [dbo].[sp_POS_SaveDamageVoucher]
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

    IF @TransType NOT IN ('NEW', 'EDIT')
        THROW 52020, 'TransType must be NEW or EDIT.', 1;

    IF @FromStoreCode IS NULL
        THROW 52021, 'Store Code is required.', 1;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.POS_Stores_definition
        WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode
    )
        THROW 52022, 'Invalid Store Code.', 1;

    IF @VoucherDate IS NULL
        THROW 52023, 'Transaction Date is required.', 1;

    IF CONVERT(DATE, @VoucherDate) > CONVERT(DATE, GETDATE())
        THROW 52024, 'Future Transaction Date is not allowed.', 1;

    IF @ReferenceDate IS NOT NULL
       AND @ReferenceDate > CONVERT(DATE, GETDATE())
        THROW 52025, 'Future Reference Date is not allowed.', 1;

    IF @Description IS NULL
        THROW 52026, 'Description is required.', 1;

    IF @InvoiceType NOT IN ('CASH', 'CREDIT')
        THROW 52027, 'Invoice Type must be Cash or Credit.', 1;

    IF ISNULL(@IsChecked, 0) = 0
        THROW 52028, 'Checked confirmation is required.', 1;

    IF NOT EXISTS (SELECT 1 FROM @Items)
        THROW 52029, 'At least one item is required.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM @Items
        WHERE NULLIF(LTRIM(RTRIM(ProductNo)), '') IS NULL
           OR NULLIF(LTRIM(RTRIM(Barcode)), '') IS NULL
           OR Uomid <= 0
           OR Qty <= 0
    )
        THROW 52030, 'Product, Barcode, UOM and positive Qty are required for every row.', 1;

    IF EXISTS
    (
        SELECT
            LTRIM(RTRIM(ProductNo)),
            LTRIM(RTRIM(Barcode)),
            Uomid
        FROM @Items
        GROUP BY
            LTRIM(RTRIM(ProductNo)),
            LTRIM(RTRIM(Barcode)),
            Uomid
        HAVING COUNT(*) > 1
    )
        THROW 52031, 'Duplicate Product/Barcode/UOM is not allowed.', 1;

    IF EXISTS
    (
        SELECT
            LTRIM(RTRIM(Barcode)),
            Uomid
        FROM @Items
        GROUP BY
            LTRIM(RTRIM(Barcode)),
            Uomid
        HAVING COUNT(*) > 1
    )
        THROW 52032, 'Duplicate Barcode/UOM stock row is not allowed.', 1;

    IF @SupplierCode IS NOT NULL
       AND NOT EXISTS
       (
           SELECT 1
           FROM dbo.POS_Suppliers
           WHERE LTRIM(RTRIM(SUPP_CODE)) = @SupplierCode
       )
        THROW 52033, 'Invalid Supplier Code.', 1;

    /* Exact Product + Barcode + UOM mapping validation. */
    IF EXISTS
    (
        SELECT 1
        FROM @Items l
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM dbo.POS_ItemPacking p
            INNER JOIN dbo.POS_UOM u
                ON u.UOM_ID = p.UnitID
            WHERE LTRIM(RTRIM(p.Product_No)) = LTRIM(RTRIM(l.ProductNo))
              AND LTRIM(RTRIM(p.BarCode)) = LTRIM(RTRIM(l.Barcode))
              AND p.UnitID = l.Uomid
        )
        OR NOT EXISTS
        (
            SELECT 1
            FROM dbo.POS_ITEM i
            WHERE LTRIM(RTRIM(i.Product_No)) = LTRIM(RTRIM(l.ProductNo))
        )
    )
        THROW 52034, 'Invalid Product/Barcode/UOM mapping found.', 1;

    DECLARE
        @Now DATETIME = GETDATE(),
        @VoucherID INT = NULL,
        @FinalVoucherNo INT = NULL,
        @FromStoreName NVARCHAR(150),
        @SupplierName NVARCHAR(250),
        @OldSupplierCode NVARCHAR(20),
        @OldSupplierName NVARCHAR(250),
        @ExistingStatus NVARCHAR(20),
        @ItemSupplierCode NVARCHAR(20),
        @NetCost DECIMAL(18,3),
        @NetSale DECIMAL(18,3);

    SELECT TOP (1)
        @FromStoreName = Store_Name
    FROM dbo.POS_Stores_definition
    WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode;

    /*
       Build one temporary row for each grid row.
       Incoming supplier values are not trusted as the final source:
       - existing EDIT rows are replaced from saved voucher details;
       - NEW/newly-added rows are replaced from the item master.
    */
    CREATE TABLE #Lines
    (
        LineID          INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        SNo             INT NULL,
        ProductNo       NVARCHAR(100) NOT NULL,
        Barcode         NVARCHAR(100) NOT NULL,
        ItemName        NVARCHAR(500) NULL,
        Uomid           INT NOT NULL,
        UomName         NVARCHAR(150) NULL,
        Qty             DECIMAL(18,3) NOT NULL,
        Packing         DECIMAL(18,3) NOT NULL,
        UnitCost        DECIMAL(18,3) NOT NULL,
        UnitPrice       DECIMAL(18,3) NOT NULL,
        SupplierCode    NVARCHAR(20) NULL,
        SupplierName    NVARCHAR(250) NULL,
        LineRemarks     NVARCHAR(300) NULL,
        IsExisting      BIT NOT NULL DEFAULT (0)
    );

    INSERT INTO #Lines
    (
        SNo, ProductNo, Barcode, ItemName,
        Uomid, UomName, Qty, Packing,
        UnitCost, UnitPrice,
        SupplierCode, SupplierName, LineRemarks,
        IsExisting
    )
    SELECT
        l.SNo,
        LTRIM(RTRIM(l.ProductNo)),
        LTRIM(RTRIM(l.Barcode)),
        NULLIF(LTRIM(RTRIM(l.ItemName)), ''),
        l.Uomid,
        NULLIF(LTRIM(RTRIM(l.UomName)), ''),
        CAST(l.Qty AS DECIMAL(18,3)),
        CAST
        (
            CASE
                WHEN ISNULL(l.Packing, 0) <= 0 THEN 1
                ELSE l.Packing
            END
            AS DECIMAL(18,3)
        ),
        CAST(ISNULL(l.UnitCost, 0) AS DECIMAL(18,3)),
        CAST(ISNULL(l.UnitPrice, 0) AS DECIMAL(18,3)),
        NULLIF(LTRIM(RTRIM(l.SupplierCode)), ''),
        NULLIF(LTRIM(RTRIM(l.SupplierName)), ''),
        NULLIF(LTRIM(RTRIM(l.LineRemarks)), ''),
        0
    FROM @Items l;

    BEGIN TRY
        BEGIN TRANSACTION;

        /* Find the exact store-wise voucher before resolving EDIT suppliers. */
        IF @TransType = 'EDIT'
        BEGIN
            IF ISNULL(@VoucherNo, 0) <= 0
                THROW 52035, 'Voucher No is required for edit.', 1;

            SELECT TOP (1)
                @VoucherID = VoucherID,
                @FinalVoucherNo = VoucherNo,
                @OldSupplierCode = NULLIF(LTRIM(RTRIM(SupplierCode)), ''),
                @OldSupplierName = NULLIF(LTRIM(RTRIM(SupplierName)), ''),
                @ExistingStatus = Status
            FROM dbo.POS_InventoryVoucherHD WITH (UPDLOCK, HOLDLOCK)
            WHERE VoucherType = 'DAMAGE'
              AND LTRIM(RTRIM(FromStoreCode)) = @FromStoreCode
              AND VoucherNo = @VoucherNo;

            IF @VoucherID IS NULL
                THROW 52036, 'Damage Voucher not found for selected Store.', 1;

            IF UPPER(ISNULL(@ExistingStatus, '')) = 'CANCELLED'
                THROW 52037, 'Cancelled Damage Voucher cannot be edited.', 1;

            /*
               Existing EDIT row:
               use the supplier saved in POS_InventoryVoucherDTL.
               Legacy blank detail supplier falls back to the old header supplier.
            */
            UPDATE l
            SET
                l.SupplierCode = COALESCE
                (
                    NULLIF(LTRIM(RTRIM(d.SupplierCode)), ''),
                    @OldSupplierCode
                ),
                l.SupplierName = COALESCE
                (
                    NULLIF(LTRIM(RTRIM(d.SupplierName)), ''),
                    @OldSupplierName
                ),
                l.IsExisting = 1
            FROM #Lines l
            CROSS APPLY
            (
                SELECT TOP (1)
                    x.VoucherDTLID,
                    x.SupplierCode,
                    x.SupplierName
                FROM dbo.POS_InventoryVoucherDTL x
                WHERE x.VoucherID = @VoucherID
                  AND LTRIM(RTRIM(x.ProductNo)) = l.ProductNo
                  AND LTRIM(RTRIM(x.Barcode)) = l.Barcode
                  AND x.Uomid = l.Uomid
                ORDER BY x.VoucherDTLID
            ) d;
        END
        ELSE
        BEGIN
            SELECT
                @FinalVoucherNo = ISNULL(MAX(VoucherNo), 0) + 1
            FROM dbo.POS_InventoryVoucherHD WITH (UPDLOCK, HOLDLOCK)
            WHERE VoucherType = 'DAMAGE'
              AND LTRIM(RTRIM(FromStoreCode)) = @FromStoreCode;
        END;

        /*
           Resolve supplier for:
           - every NEW row; and
           - rows newly added during EDIT.

           Selected-store item rows are preferred. If the item master has no
           row for the selected store, a global Product_No fallback is used.
           Multiple different suppliers for the chosen scope are rejected.
        */
        SELECT
            l.LineID,
            CASE
                WHEN storeScope.CandidateRows > 0 THEN storeScope.CandidateRows
                WHEN neutralScope.CandidateRows > 0 THEN neutralScope.CandidateRows
                ELSE globalScope.CandidateRows
            END AS CandidateRows,
            CASE
                WHEN storeScope.CandidateRows > 0 THEN storeScope.SupplierCount
                WHEN neutralScope.CandidateRows > 0 THEN neutralScope.SupplierCount
                ELSE globalScope.SupplierCount
            END AS SupplierCount,
            CASE
                WHEN storeScope.CandidateRows > 0 THEN storeScope.SupplierCode
                WHEN neutralScope.CandidateRows > 0 THEN neutralScope.SupplierCode
                ELSE globalScope.SupplierCode
            END AS SupplierCode
        INTO #MasterSupplier
        FROM #Lines l
        OUTER APPLY
        (
            SELECT
                COUNT(*) AS CandidateRows,
                COUNT
                (
                    DISTINCT ISNULL
                    (
                        NULLIF(LTRIM(RTRIM(i.SUPP_CODE)), ''),
                        ''
                    )
                ) AS SupplierCount,
                NULLIF
                (
                    MAX
                    (
                        ISNULL
                        (
                            NULLIF(LTRIM(RTRIM(i.SUPP_CODE)), ''),
                            ''
                        )
                    ),
                    ''
                ) AS SupplierCode
            FROM dbo.POS_ITEM i
            WHERE LTRIM(RTRIM(i.Product_No)) = l.ProductNo
              AND LTRIM(RTRIM(CONVERT(NVARCHAR(20), i.Store_No))) = @FromStoreCode
        ) storeScope
        OUTER APPLY
        (
            SELECT
                COUNT(*) AS CandidateRows,
                COUNT
                (
                    DISTINCT ISNULL
                    (
                        NULLIF(LTRIM(RTRIM(i.SUPP_CODE)), ''),
                        ''
                    )
                ) AS SupplierCount,
                NULLIF
                (
                    MAX
                    (
                        ISNULL
                        (
                            NULLIF(LTRIM(RTRIM(i.SUPP_CODE)), ''),
                            ''
                        )
                    ),
                    ''
                ) AS SupplierCode
            FROM dbo.POS_ITEM i
            WHERE LTRIM(RTRIM(i.Product_No)) = l.ProductNo
              AND NULLIF(LTRIM(RTRIM(CONVERT(NVARCHAR(20), i.Store_No))), '') IS NULL
        ) neutralScope
        OUTER APPLY
        (
            SELECT
                COUNT(*) AS CandidateRows,
                COUNT
                (
                    DISTINCT ISNULL
                    (
                        NULLIF(LTRIM(RTRIM(i.SUPP_CODE)), ''),
                        ''
                    )
                ) AS SupplierCount,
                NULLIF
                (
                    MAX
                    (
                        ISNULL
                        (
                            NULLIF(LTRIM(RTRIM(i.SUPP_CODE)), ''),
                            ''
                        )
                    ),
                    ''
                ) AS SupplierCode
            FROM dbo.POS_ITEM i
            WHERE LTRIM(RTRIM(i.Product_No)) = l.ProductNo
        ) globalScope
        WHERE l.IsExisting = 0;

        IF EXISTS
        (
            SELECT 1
            FROM #MasterSupplier
            WHERE ISNULL(CandidateRows, 0) = 0
        )
            THROW 52044, 'Selected item was not found in Item Master.', 1;

        IF EXISTS
        (
            SELECT 1
            FROM #MasterSupplier
            WHERE ISNULL(SupplierCount, 0) > 1
        )
            THROW 52043, 'Item Master has multiple Suppliers for one or more selected items.', 1;

        UPDATE l
        SET
            l.SupplierCode = m.SupplierCode,
            l.SupplierName = COALESCE
            (
                NULLIF(LTRIM(RTRIM(s.SUPP_NAME_ENG)), ''),
                NULLIF(LTRIM(RTRIM(s.SUPP_NAME)), ''),
                NULLIF(LTRIM(RTRIM(i.SUPP_NAME_ENG)), ''),
                NULLIF(LTRIM(RTRIM(i.SUPP_NAME)), ''),
                l.SupplierName
            )
        FROM #Lines l
        INNER JOIN #MasterSupplier m
            ON m.LineID = l.LineID
        OUTER APPLY
        (
            SELECT TOP (1)
                x.SUPP_NAME_ENG,
                x.SUPP_NAME
            FROM dbo.POS_ITEM x
            WHERE LTRIM(RTRIM(x.Product_No)) = l.ProductNo
              AND ISNULL(NULLIF(LTRIM(RTRIM(x.SUPP_CODE)), ''), '')
                  = ISNULL(m.SupplierCode, '')
            ORDER BY
                CASE
                    WHEN LTRIM(RTRIM(CONVERT(NVARCHAR(20), x.Store_No))) = @FromStoreCode
                        THEN 0
                    WHEN NULLIF(LTRIM(RTRIM(CONVERT(NVARCHAR(20), x.Store_No))), '') IS NULL
                        THEN 1
                    ELSE 2
                END,
                ISNULL(x.SUPP_NAME_ENG, ''),
                ISNULL(x.SUPP_NAME, '')
        ) i
        LEFT JOIN dbo.POS_Suppliers s
            ON LTRIM(RTRIM(s.SUPP_CODE)) = m.SupplierCode
        WHERE l.IsExisting = 0;

        /* One Damage Voucher continues to have one supplier. */
        IF
        (
            SELECT COUNT
            (
                DISTINCT ISNULL
                (
                    NULLIF(LTRIM(RTRIM(SupplierCode)), ''),
                    ''
                )
            )
            FROM #Lines
        ) > 1
            THROW 52040, 'All items in one Damage Voucher must belong to the same Supplier.', 1;

        SELECT
            @ItemSupplierCode = MAX(NULLIF(LTRIM(RTRIM(SupplierCode)), ''))
        FROM #Lines;

        IF @SupplierCode IS NOT NULL
           AND @ItemSupplierCode IS NOT NULL
           AND LTRIM(RTRIM(@SupplierCode)) <> LTRIM(RTRIM(@ItemSupplierCode))
            THROW 52041, 'Header Supplier does not match selected item Supplier.', 1;

        SET @SupplierCode = COALESCE(@ItemSupplierCode, @SupplierCode);

        IF @SupplierCode IS NOT NULL
           AND NOT EXISTS
           (
               SELECT 1
               FROM dbo.POS_Suppliers
               WHERE LTRIM(RTRIM(SUPP_CODE)) = @SupplierCode
           )
            THROW 52042, 'Selected item Supplier is not available in Supplier master.', 1;

        SELECT TOP (1)
            @SupplierName = COALESCE
            (
                NULLIF(SUPP_NAME_ENG, ''),
                NULLIF(SUPP_NAME, ''),
                SUPP_CODE
            )
        FROM dbo.POS_Suppliers
        WHERE @SupplierCode IS NOT NULL
          AND LTRIM(RTRIM(SUPP_CODE)) = @SupplierCode;

        UPDATE #Lines
        SET
            SupplierCode = @SupplierCode,
            SupplierName = COALESCE
            (
                NULLIF(LTRIM(RTRIM(SupplierName)), ''),
                @SupplierName
            );

        IF @ReferenceNo IS NOT NULL
           AND EXISTS
           (
               SELECT 1
               FROM dbo.POS_InventoryVoucherHD h WITH (UPDLOCK, HOLDLOCK)
               WHERE h.VoucherType = 'DAMAGE'
                 AND LTRIM(RTRIM(h.FromStoreCode)) = @FromStoreCode
                 AND LTRIM(RTRIM(ISNULL(h.ReferenceNo, ''))) = @ReferenceNo
                 AND h.VoucherID <> ISNULL(@VoucherID, 0)
           )
            THROW 52038, 'Duplicate Reference No is not allowed for the selected Store.', 1;

        IF @TransType = 'EDIT'
        BEGIN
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

            /*
               Keep the exact current detail rows before deleting anything.
               Voucher detail deletion is always based on VoucherID.
            */
            SELECT
                ROW_NUMBER() OVER (ORDER BY d.VoucherDTLID) AS RowNo,
                LTRIM(RTRIM(d.Barcode)) AS Barcode,
                d.Uomid,
                CAST(d.Qty AS DECIMAL(18,3)) AS Qty
            INTO #OldDamageLines
            FROM dbo.POS_InventoryVoucherDTL d WITH (UPDLOCK, HOLDLOCK)
            WHERE d.VoucherID = @VoucherID;

            IF NOT EXISTS (SELECT 1 FROM #OldDamageLines)
                THROW 52045, 'Damage Voucher has no saved item details.', 1;

            /*
               Physically delete exactly one active DAMAGE_OUT row for every
               old detail line. No DAMAGE_EDIT_REV row is inserted.
            */
            DECLARE
                @DamageRowNo INT = 1,
                @DamageMaxRowNo INT,
                @OldDamageBarcode NVARCHAR(100),
                @OldDamageUomid INT,
                @OldDamageQty DECIMAL(18,3),
                @DeletedDamageRows INT;

            SELECT @DamageMaxRowNo = MAX(RowNo)
            FROM #OldDamageLines;

            WHILE @DamageRowNo <= ISNULL(@DamageMaxRowNo, 0)
            BEGIN
                SELECT
                    @OldDamageBarcode = Barcode,
                    @OldDamageUomid = Uomid,
                    @OldDamageQty = Qty
                FROM #OldDamageLines
                WHERE RowNo = @DamageRowNo;

                ;WITH PickDamageStockRow AS
                (
                    SELECT TOP (1) s.*
                    FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                    WHERE UPPER(LTRIM(RTRIM(ISNULL(s.Doctype, '')))) = 'DAMAGE_OUT'
                      AND TRY_CONVERT(INT, s.InvoiceNo) = @FinalVoucherNo
                      AND LTRIM(RTRIM(s.Store_Code)) = @FromStoreCode
                      AND LTRIM(RTRIM(s.ItemCode)) = @OldDamageBarcode
                      AND s.uomid = @OldDamageUomid
                      AND ABS
                          (
                              TRY_CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0))
                              + @OldDamageQty
                          ) < 0.0005
                )
                DELETE FROM PickDamageStockRow;

                SET @DeletedDamageRows = @@ROWCOUNT;

                IF @DeletedDamageRows <> 1
                    THROW 52046, 'Old DAMAGE_OUT stock row was not found exactly. Edit stopped.', 1;

                SET @DamageRowNo += 1;
            END;

            DELETE FROM dbo.POS_InventoryVoucherDTL
            WHERE VoucherID = @VoucherID;

            SET @DeletedDamageRows = @@ROWCOUNT;

            IF @DeletedDamageRows <> (SELECT COUNT(*) FROM #OldDamageLines)
                THROW 52047, 'Old Damage detail deletion failed. Edit stopped.', 1;
        END;

        /* Server stock validation after the old quantity is restored during EDIT. */
        IF EXISTS
        (
            SELECT 1
            FROM #Lines l
            OUTER APPLY
            (
                SELECT
                    SUM(CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0))) AS BalanceQty
                FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                WHERE LTRIM(RTRIM(s.Store_Code)) = @FromStoreCode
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
                @Description,
                CASE @InvoiceType WHEN 'CASH' THEN 'Cash' ELSE 'Credit' END,
                @NetCost, @NetSale, @Remarks, @IsChecked, 'POSTED',
                @UserName, @Now
            );

            SET @VoucherID = SCOPE_IDENTITY();
        END
        ELSE
        BEGIN
            UPDATE dbo.POS_InventoryVoucherHD
            SET
                VoucherDate = @VoucherDate,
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
            WHERE VoucherID = @VoucherID
              AND VoucherType = 'DAMAGE'
              AND LTRIM(RTRIM(FromStoreCode)) = @FromStoreCode
              AND VoucherNo = @FinalVoucherNo
              AND UPPER(LTRIM(RTRIM(ISNULL(Status, '')))) = 'POSTED';

            IF @@ROWCOUNT <> 1
                THROW 52048, 'Damage header update failed because voucher parameters changed.', 1;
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
        ORDER BY SNo, LineID;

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

        /* POS_InventoryTranLog is intentionally not inserted or updated. */

        COMMIT TRANSACTION;

        SELECT
            1 AS Success,
            @VoucherID AS VoucherID,
            @FinalVoucherNo AS VoucherNo,
            CAST('DAMAGE' AS NVARCHAR(20)) AS VoucherType,
            CASE
                WHEN @TransType = 'EDIT'
                    THEN 'Damage Voucher updated successfully.'
                ELSE 'Damage Voucher saved successfully.'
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
   CANCEL DAMAGE VOUCHER

   - Finds exact voucher by DAMAGE + Store + Voucher No
   - Copies old HD/DTL to audit LOG tables
   - Physically deletes exact current DAMAGE_OUT rows
   - Keeps HD and DTL current voucher data
   - Marks header CANCELLED
   - POS_InventoryTranLog is intentionally not used
   ============================================================= */
ALTER PROCEDURE [dbo].[sp_POS_CancelDamageVoucher]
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
    SET @Remarks = COALESCE
    (
        NULLIF(LTRIM(RTRIM(ISNULL(@Remarks, ''))), ''),
        'Damage Voucher cancelled.'
    );

    IF ISNULL(@VoucherNo, 0) <= 0
        THROW 52050, 'Voucher No is required.', 1;

    IF @FromStoreCode IS NULL
        THROW 52051, 'Store Code is required.', 1;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.POS_Stores_definition
        WHERE LTRIM(RTRIM(Store_Code)) = @FromStoreCode
    )
        THROW 52052, 'Invalid Store Code.', 1;

    DECLARE
        @VoucherID INT = NULL,
        @Status NVARCHAR(20),
        @Now DATETIME = GETDATE();

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT TOP (1)
            @VoucherID = VoucherID,
            @Status = UPPER(LTRIM(RTRIM(ISNULL(Status, ''))))
        FROM dbo.POS_InventoryVoucherHD WITH (UPDLOCK, HOLDLOCK)
        WHERE VoucherType = 'DAMAGE'
          AND LTRIM(RTRIM(FromStoreCode)) = @FromStoreCode
          AND VoucherNo = @VoucherNo;

        IF @VoucherID IS NULL
            THROW 52053, 'Damage Voucher not found for selected Store.', 1;

        IF @Status = 'CANCELLED'
            THROW 52054, 'Damage Voucher is already cancelled.', 1;

        IF @Status <> 'POSTED'
            THROW 52055, 'Only POSTED Damage Voucher can be cancelled.', 1;

        IF NOT EXISTS
        (
            SELECT 1
            FROM dbo.POS_InventoryVoucherDTL
            WHERE VoucherID = @VoucherID
        )
            THROW 52056, 'Damage Voucher has no saved item details.', 1;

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

        SELECT
            ROW_NUMBER() OVER (ORDER BY d.VoucherDTLID) AS RowNo,
            LTRIM(RTRIM(d.Barcode)) AS Barcode,
            d.Uomid,
            CAST(d.Qty AS DECIMAL(18,3)) AS Qty
        INTO #CancelDamageLines
        FROM dbo.POS_InventoryVoucherDTL d WITH (UPDLOCK, HOLDLOCK)
        WHERE d.VoucherID = @VoucherID;

        DECLARE
            @RowNo INT = 1,
            @MaxRowNo INT,
            @Barcode NVARCHAR(100),
            @Uomid INT,
            @Qty DECIMAL(18,3),
            @DeletedRows INT;

        SELECT @MaxRowNo = MAX(RowNo)
        FROM #CancelDamageLines;

        WHILE @RowNo <= ISNULL(@MaxRowNo, 0)
        BEGIN
            SELECT
                @Barcode = Barcode,
                @Uomid = Uomid,
                @Qty = Qty
            FROM #CancelDamageLines
            WHERE RowNo = @RowNo;

            ;WITH PickDamageStockRow AS
            (
                SELECT TOP (1) s.*
                FROM dbo.POS_Stock s WITH (UPDLOCK, HOLDLOCK)
                WHERE UPPER(LTRIM(RTRIM(ISNULL(s.Doctype, '')))) = 'DAMAGE_OUT'
                  AND TRY_CONVERT(INT, s.InvoiceNo) = @VoucherNo
                  AND LTRIM(RTRIM(s.Store_Code)) = @FromStoreCode
                  AND LTRIM(RTRIM(s.ItemCode)) = @Barcode
                  AND s.uomid = @Uomid
                  AND ABS
                      (
                          TRY_CONVERT(DECIMAL(18,3), ISNULL(s.StockQty, 0))
                          + @Qty
                      ) < 0.0005
            )
            DELETE FROM PickDamageStockRow;

            SET @DeletedRows = @@ROWCOUNT;

            IF @DeletedRows <> 1
                THROW 52057, 'DAMAGE_OUT stock row was not found exactly. Cancel stopped.', 1;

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
          AND VoucherType = 'DAMAGE'
          AND LTRIM(RTRIM(FromStoreCode)) = @FromStoreCode
          AND VoucherNo = @VoucherNo
          AND UPPER(LTRIM(RTRIM(ISNULL(Status, '')))) = 'POSTED';

        IF @@ROWCOUNT <> 1
            THROW 52058, 'Damage header cancel update failed because voucher parameters changed.', 1;

        /* HD and DTL are retained. POS_InventoryTranLog is untouched. */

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
