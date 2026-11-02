USE [MVCERP]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/*
    Safe multi-store transaction search for Purchase / Purchase Return.

    Fixes:
    1. Ds_Date is returned as a real DATE using TRY_CONVERT, so invalid/legacy
       string date formats do not crash Convert.ToDateTime() in the controller.
    2. Supplier master duplicates cannot duplicate transaction rows.
    3. Missing supplier-master row does not hide a saved transaction.
    4. Output column names exactly match PurchaseReturnController.
    5. Existing save/update/stock procedures are not touched.
*/
ALTER PROCEDURE [dbo].[sp_SearchTransactionModal]
(
    @DocType     NVARCHAR(50)  = NULL,
    @TranNo      NVARCHAR(50)  = NULL,
    @StoreCode   NVARCHAR(50)  = NULL,
    @InvoiceNo   NVARCHAR(50)  = NULL,
    @SuppCode    NVARCHAR(50)  = NULL,
    @SuppName    NVARCHAR(200) = NULL,
    @Language    NVARCHAR(20)  = N'en',
    @PageNumber  INT           = 1,
    @PageSize    INT           = 20
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @DocType = NULLIF(LTRIM(RTRIM(ISNULL(@DocType, N''))), N'');
    SET @TranNo = NULLIF(LTRIM(RTRIM(ISNULL(@TranNo, N''))), N'');
    SET @StoreCode = NULLIF(LTRIM(RTRIM(ISNULL(@StoreCode, N''))), N'');
    SET @InvoiceNo = NULLIF(LTRIM(RTRIM(ISNULL(@InvoiceNo, N''))), N'');
    SET @SuppCode = NULLIF(LTRIM(RTRIM(ISNULL(@SuppCode, N''))), N'');
    SET @SuppName = NULLIF(LTRIM(RTRIM(ISNULL(@SuppName, N''))), N'');
    SET @Language = LOWER(LTRIM(RTRIM(ISNULL(@Language, N'en'))));

    IF ISNULL(@PageNumber, 0) < 1
        SET @PageNumber = 1;

    IF ISNULL(@PageSize, 0) < 1
        SET @PageSize = 20;

    IF @PageSize > 100
        SET @PageSize = 100;

    /* One row per supplier code, even if supplier master contains duplicates. */
    ;WITH SupplierMaster AS
    (
        SELECT
            LTRIM(RTRIM(SUPP_CODE)) AS SUPP_CODE,
            MAX(NULLIF(LTRIM(RTRIM(SUPP_NAME)), N'')) AS SUPP_NAME,
            MAX(NULLIF(LTRIM(RTRIM(SUPP_NAME_ENG)), N'')) AS SUPP_NAME_ENG
        FROM dbo.POS_Suppliers
        WHERE NULLIF(LTRIM(RTRIM(ISNULL(SUPP_CODE, N''))), N'') IS NOT NULL
        GROUP BY LTRIM(RTRIM(SUPP_CODE))
    ),
    TranCTE AS
    (
        SELECT
            HD.Ds_TransNo,
            HD.Ds_InvoiceNo,

            /*
                POS_PurchaseHD.Ds_Date is a string in the current EF model.
                Support old and new saved formats without throwing an exception.
            */
            COALESCE
            (
                TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(HD.Ds_Date)), N''), 23),  -- yyyy-MM-dd
                TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(HD.Ds_Date)), N''), 105), -- dd-MM-yyyy
                TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(HD.Ds_Date)), N''), 103), -- dd/MM/yyyy
                TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(HD.Ds_Date)), N''), 101), -- MM/dd/yyyy
                TRY_CONVERT(DATE, NULLIF(LTRIM(RTRIM(HD.Ds_Date)), N''))
            ) AS Ds_Date,

            HD.SUPP_CODE,
            CAST(ISNULL(HD.NetTotal, 0) AS DECIMAL(18,3)) AS NetTotal,
            CAST(ISNULL(HD.NetTotalSale, 0) AS DECIMAL(18,3)) AS NetTotalSale,

            CAST
            (
                CASE
                    WHEN @Language IN (N'arb', N'ar')
                        THEN COALESCE
                        (
                            SM.SUPP_NAME,
                            SM.SUPP_NAME_ENG,
                            NULLIF(LTRIM(RTRIM(HD.SUPP_NAME)), N''),
                            HD.SUPP_CODE,
                            N''
                        )
                    ELSE COALESCE
                        (
                            SM.SUPP_NAME_ENG,
                            SM.SUPP_NAME,
                            NULLIF(LTRIM(RTRIM(HD.SUPP_NAME)), N''),
                            HD.SUPP_CODE,
                            N''
                        )
                END
                AS NVARCHAR(250)
            ) AS Supp_Name,

            COUNT(*) OVER() AS TotalRecords

        FROM dbo.POS_PurchaseHD HD

        LEFT JOIN SupplierMaster SM
            ON SM.SUPP_CODE = LTRIM(RTRIM(HD.SUPP_CODE))

        WHERE
            LTRIM(RTRIM(ISNULL(HD.Doc_Type, N''))) = @DocType
            AND LTRIM(RTRIM(ISNULL(HD.Store_Code, N''))) = @StoreCode

            AND
            (
                @SuppCode IS NULL
                OR LTRIM(RTRIM(ISNULL(HD.SUPP_CODE, N''))) = @SuppCode
            )

            AND
            (
                @TranNo IS NULL
                OR CONVERT(NVARCHAR(50), HD.Ds_TransNo)
                   LIKE N'%' + @TranNo + N'%'
            )

            AND
            (
                @InvoiceNo IS NULL
                OR LTRIM(RTRIM(ISNULL(HD.Ds_InvoiceNo, N'')))
                   LIKE N'%' + @InvoiceNo + N'%'
            )

            AND
            (
                @SuppName IS NULL
                OR ISNULL(SM.SUPP_NAME, N'')
                   LIKE N'%' + @SuppName + N'%'
                OR ISNULL(SM.SUPP_NAME_ENG, N'')
                   LIKE N'%' + @SuppName + N'%'
                OR ISNULL(HD.SUPP_NAME, N'')
                   LIKE N'%' + @SuppName + N'%'
            )
    )
    SELECT
        Ds_TransNo,
        Ds_InvoiceNo,
        Ds_Date,
        SUPP_CODE,
        NetTotal,
        NetTotalSale,
        Supp_Name,
        TotalRecords
    FROM TranCTE
    ORDER BY
        ISNULL(Ds_TransNo, 0) DESC,
        ISNULL(Ds_InvoiceNo, N'') DESC
    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO

/*
-- Smoke test: replace 1 with an existing store code.
EXEC dbo.sp_SearchTransactionModal
     @DocType = N'Purchase Return',
     @StoreCode = N'1',
     @Language = N'en',
     @PageNumber = 1,
     @PageSize = 10;
*/
