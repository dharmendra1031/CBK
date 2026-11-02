-- Add once per client database. Existing POS setups keep current Y behavior.
-- Y = automatic same-name/default SubGroup; N = manually select from Group list.
IF OBJECT_ID(N'dbo.POS_AppSetup', N'U') IS NULL
    THROW 50000, 'dbo.POS_AppSetup table does not exist.', 1;

IF COL_LENGTH('dbo.POS_AppSetup', 'SubGroupAuto') IS NULL
BEGIN
    ALTER TABLE dbo.POS_AppSetup
    ADD SubGroupAuto NVARCHAR(1) NOT NULL
        CONSTRAINT DF_POS_AppSetup_SubGroupAuto DEFAULT (N'Y') WITH VALUES;
END;

IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.POS_AppSetup')
      AND name = N'CK_POS_AppSetup_SubGroupAuto'
)
BEGIN
    ALTER TABLE dbo.POS_AppSetup
    ADD CONSTRAINT CK_POS_AppSetup_SubGroupAuto
        CHECK (SubGroupAuto IN (N'Y', N'N'));
END;

-- Read-only verification. Set individual Store/POS rows to N after approval.
SELECT id, store_code, PosNo, SubGroupAuto
FROM dbo.POS_AppSetup
ORDER BY store_code, PosNo, id;

-- To enable N for one POS (replace placeholders after checking rows):
-- UPDATE dbo.POS_AppSetup SET SubGroupAuto = 'N'
-- WHERE store_code = '<STORE_CODE>' AND PosNo = <POS_NUMBER>;
