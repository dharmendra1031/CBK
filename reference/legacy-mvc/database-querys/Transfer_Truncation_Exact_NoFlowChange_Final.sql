/*
Transfer Voucher - Exact Truncation Fix Only
Purpose:
  Fix "String or binary data would be truncated" during Transfer EDIT
  without changing any existing transfer flow, stock validation,
  store-wise numbering, Admin/session-store logic, or reversal logic.

Exact change inside:
  dbo.sp_POS_SaveTransferVoucherStoreWise

FROM:
  TRANSFER_EDIT_REV_OUT   -- 21 characters

TO:
  TRANSFER_EDIT_REVOUT    -- 20 characters
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @ProcName NVARCHAR(300) = N'dbo.sp_POS_SaveTransferVoucherStoreWise';
    DECLARE @ObjectId INT = OBJECT_ID(@ProcName, N'P');
    DECLARE @Definition NVARCHAR(MAX);
    DECLARE @UpperDefinition NVARCHAR(MAX);
    DECLARE @CreatePos INT;

    IF @ObjectId IS NULL
        THROW 51000, 'Procedure dbo.sp_POS_SaveTransferVoucherStoreWise was not found.', 1;

    SELECT @Definition = sm.definition
    FROM sys.sql_modules AS sm
    WHERE sm.object_id = @ObjectId;

    IF NULLIF(@Definition, N'') IS NULL
        THROW 51001, 'Procedure definition could not be read. Check that it is not encrypted.', 1;

    IF CHARINDEX(N'TRANSFER_EDIT_REV_OUT', @Definition) = 0
    BEGIN
        IF CHARINDEX(N'TRANSFER_EDIT_REVOUT', @Definition) > 0
            THROW 51002, 'Exact truncation fix is already applied. No change was made.', 1;

        THROW 51003, 'Expected text TRANSFER_EDIT_REV_OUT was not found. No procedure change was made.', 1;
    END;

    SET @Definition = REPLACE(
        @Definition,
        N'TRANSFER_EDIT_REV_OUT',
        N'TRANSFER_EDIT_REVOUT'
    );

    SET @UpperDefinition = UPPER(@Definition);

    IF CHARINDEX(N'CREATE OR ALTER', @UpperDefinition) = 0
    BEGIN
        SET @CreatePos = CHARINDEX(N'CREATE', @UpperDefinition);

        IF @CreatePos = 0
            THROW 51004, 'CREATE keyword was not found in the procedure definition.', 1;

        SET @Definition = STUFF(@Definition, @CreatePos, 6, N'ALTER');
    END;

    EXEC sys.sp_executesql @Definition;

    DECLARE @UpdatedDefinition NVARCHAR(MAX) =
        OBJECT_DEFINITION(OBJECT_ID(@ProcName, N'P'));

    IF CHARINDEX(N'TRANSFER_EDIT_REV_OUT', @UpdatedDefinition) > 0
        THROW 51005, 'Old over-length value still exists after ALTER.', 1;

    IF CHARINDEX(N'TRANSFER_EDIT_REVOUT', @UpdatedDefinition) = 0
        THROW 51006, 'New 20-character value was not found after ALTER.', 1;

    COMMIT TRANSACTION;

    SELECT
        CAST(1 AS BIT) AS Success,
        N'Only TRANSFER_EDIT_REV_OUT was changed to TRANSFER_EDIT_REVOUT. Existing transfer flow remains unchanged.' AS Message;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
