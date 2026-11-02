USE [POSDBM];
GO

SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.POS_InventoryVoucherHD', N'U') IS NULL
        THROW 51000, 'dbo.POS_InventoryVoucherHD table is missing.', 1;

    IF COL_LENGTH('dbo.POS_InventoryVoucherHD', 'SupplierName') IS NULL
        ALTER TABLE dbo.POS_InventoryVoucherHD ADD SupplierName NVARCHAR(250) NULL;

    IF COL_LENGTH('dbo.POS_InventoryVoucherHD', 'ReferenceNo') IS NULL
        ALTER TABLE dbo.POS_InventoryVoucherHD ADD ReferenceNo NVARCHAR(50) NULL;

    IF COL_LENGTH('dbo.POS_InventoryVoucherHD', 'ReferenceDate') IS NULL
        ALTER TABLE dbo.POS_InventoryVoucherHD ADD ReferenceDate DATE NULL;

    IF COL_LENGTH('dbo.POS_InventoryVoucherHD', 'Description') IS NULL
        ALTER TABLE dbo.POS_InventoryVoucherHD ADD Description NVARCHAR(500) NULL;

    IF COL_LENGTH('dbo.POS_InventoryVoucherHD', 'InvoiceType') IS NULL
        ALTER TABLE dbo.POS_InventoryVoucherHD ADD InvoiceType NVARCHAR(20) NULL;

    UPDATE dbo.POS_InventoryVoucherHD
    SET Description = NULLIF(LTRIM(RTRIM(Remarks)), '')
    WHERE VoucherType = 'DAMAGE'
      AND NULLIF(LTRIM(RTRIM(ISNULL(Description, ''))), '') IS NULL;

    UPDATE dbo.POS_InventoryVoucherHD
    SET InvoiceType = 'Credit'
    WHERE VoucherType = 'DAMAGE'
      AND NULLIF(LTRIM(RTRIM(ISNULL(InvoiceType, ''))), '') IS NULL;

    IF NOT EXISTS
    (
        SELECT 1
        FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'dbo.POS_InventoryVoucherHD')
          AND name = N'IX_POS_InventoryVoucherHD_DamageStoreNo'
    )
    BEGIN
        CREATE NONCLUSTERED INDEX IX_POS_InventoryVoucherHD_DamageStoreNo
            ON dbo.POS_InventoryVoucherHD (VoucherType, FromStoreCode, VoucherNo)
            INCLUDE (VoucherDate, Status, SupplierCode, ReferenceNo, NetCost, NetSale);
    END;

    IF OBJECT_ID(N'dbo.sp_POS_GetNextInventoryVoucherNo', N'P') IS NULL
        THROW 51001, 'dbo.sp_POS_GetNextInventoryVoucherNo procedure is missing.', 1;

    IF OBJECT_ID(N'dbo.sp_POS_SaveInventoryVoucher', N'P') IS NULL
        THROW 51002, 'dbo.sp_POS_SaveInventoryVoucher procedure is missing.', 1;

    IF OBJECT_ID(N'dbo.sp_POS_CancelInventoryVoucher', N'P') IS NULL
        THROW 51003, 'dbo.sp_POS_CancelInventoryVoucher procedure is missing.', 1;

    IF TYPE_ID(N'dbo.POS_InventoryVoucherItemType') IS NULL
        THROW 51004, 'dbo.POS_InventoryVoucherItemType table type is missing.', 1;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO

/*
Flow used by the MVC patch:
1. NEW/EDIT calls dbo.sp_POS_SaveInventoryVoucher with @VoucherType = 'DAMAGE'.
2. The existing inventory procedure writes POS_InventoryVoucherHD/DTL, reduces source-store
   stock and writes POS_InventoryTranLog exactly like Transfer OUT flow, but without To Store IN.
3. The MVC action writes the five Damage-only header fields in the same SQL transaction.
4. Cancel calls dbo.sp_POS_CancelInventoryVoucher with @VoucherType = 'DAMAGE'; the existing
   cancellation flow restores source-store stock and marks the voucher CANCELLED.
*/
