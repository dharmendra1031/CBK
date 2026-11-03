USE [CBKDev];
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Email nvarchar(256) = N'admin@cbk.local';
DECLARE @PasswordHash nvarchar(max) = N'PASTE_IDENTITY_PASSWORD_HASH_HERE';
DECLARE @UserId bigint;
DECLARE @RoleId bigint;

IF LEN(@PasswordHash) < 80
    THROW 50001, 'Generate an ASP.NET Core Identity password hash and paste it into @PasswordHash first.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    SELECT @RoleId = Id
    FROM dbo.AspNetRoles WITH (UPDLOCK, HOLDLOCK)
    WHERE NormalizedName = N'ADMIN';

    IF @RoleId IS NULL
    BEGIN
        INSERT INTO dbo.AspNetRoles ([Name], NormalizedName, ConcurrencyStamp)
        VALUES (N'Admin', N'ADMIN', CONVERT(varchar(64), CRYPT_GEN_RANDOM(32), 2));

        SET @RoleId = CONVERT(bigint, SCOPE_IDENTITY());
    END;

    SELECT @UserId = Id
    FROM dbo.AspNetUsers WITH (UPDLOCK, HOLDLOCK)
    WHERE NormalizedUserName = UPPER(@Email);

    IF @UserId IS NOT NULL
        THROW 50002, 'Admin login already exists. Existing password was not changed.', 1;

    INSERT INTO dbo.AspNetUsers
    (
        UserName, NormalizedUserName, Email, NormalizedEmail,
        EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp,
        PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount
    )
    VALUES
    (
        @Email, UPPER(@Email), @Email, UPPER(@Email),
        1, @PasswordHash,
        CONVERT(varchar(64), CRYPT_GEN_RANDOM(32), 2),
        CONVERT(varchar(64), CRYPT_GEN_RANDOM(32), 2),
        0, 0, 1, 0
    );

    SET @UserId = CONVERT(bigint, SCOPE_IDENTITY());

    INSERT INTO dbo.AspNetUserRoles (UserId, RoleId)
    VALUES (@UserId, @RoleId);

    COMMIT TRANSACTION;

    SELECT u.Id, u.Email, r.Name AS [Role]
    FROM dbo.AspNetUsers AS u
    INNER JOIN dbo.AspNetUserRoles AS ur ON ur.UserId = u.Id
    INNER JOIN dbo.AspNetRoles AS r ON r.Id = ur.RoleId
    WHERE u.Id = @UserId;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
