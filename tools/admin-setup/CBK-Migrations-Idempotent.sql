IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] bigint NOT NULL IDENTITY,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] bigint NOT NULL IDENTITY,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [Brands] (
        [Id] bigint NOT NULL IDENTITY,
        [Code] nvarchar(20) NOT NULL,
        [EnglishName] nvarchar(150) NOT NULL,
        [ArabicName] nvarchar(150) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Brands] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [Categories] (
        [Id] bigint NOT NULL IDENTITY,
        [Code] nvarchar(20) NOT NULL,
        [EnglishName] nvarchar(150) NOT NULL,
        [ArabicName] nvarchar(150) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [Locations] (
        [Id] bigint NOT NULL IDENTITY,
        [EnglishName] nvarchar(150) NOT NULL,
        [ArabicName] nvarchar(150) NOT NULL,
        [IsMain] bit NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Locations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [Suppliers] (
        [Id] bigint NOT NULL IDENTITY,
        [EnglishName] nvarchar(150) NOT NULL,
        [ArabicName] nvarchar(150) NOT NULL,
        [Mobile] nvarchar(30) NULL,
        [Email] nvarchar(254) NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Suppliers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [Units] (
        [Id] bigint NOT NULL IDENTITY,
        [Code] nvarchar(10) NOT NULL,
        [Name] nvarchar(50) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Units] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] bigint NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] bigint NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] bigint NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] bigint NOT NULL,
        [RoleId] bigint NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] bigint NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [OpeningStocks] (
        [Id] bigint NOT NULL IDENTITY,
        [EntryDate] datetime2 NOT NULL,
        [MainLocationId] bigint NOT NULL,
        [Remarks] nvarchar(500) NULL,
        [IsPosted] bit NOT NULL,
        [PostedAt] datetime2 NULL,
        CONSTRAINT [PK_OpeningStocks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OpeningStocks_Locations_MainLocationId] FOREIGN KEY ([MainLocationId]) REFERENCES [Locations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [StockTransfers] (
        [Id] bigint NOT NULL IDENTITY,
        [FromLocationId] bigint NOT NULL,
        [ToLocationId] bigint NOT NULL,
        [RequestedById] bigint NOT NULL,
        [RequestedAt] datetime2 NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [Remarks] nvarchar(500) NULL,
        [ReviewedById] bigint NULL,
        [ReviewedAt] datetime2 NULL,
        [ReviewRemarks] nvarchar(500) NULL,
        [ExecutedById] bigint NULL,
        [ExecutedAt] datetime2 NULL,
        CONSTRAINT [PK_StockTransfers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StockTransfers_Locations_FromLocationId] FOREIGN KEY ([FromLocationId]) REFERENCES [Locations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockTransfers_Locations_ToLocationId] FOREIGN KEY ([ToLocationId]) REFERENCES [Locations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [PurchaseOrders] (
        [Id] bigint NOT NULL IDENTITY,
        [PoNumber] nvarchar(50) NOT NULL,
        [PoDate] datetime2 NOT NULL,
        [SupplierId] bigint NOT NULL,
        [Remarks] nvarchar(500) NULL,
        [Status] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_PurchaseOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PurchaseOrders_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Suppliers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [Items] (
        [Id] bigint NOT NULL IDENTITY,
        [Code] nvarchar(40) NOT NULL,
        [EnglishName] nvarchar(200) NOT NULL,
        [ArabicName] nvarchar(200) NULL,
        [CategoryId] bigint NOT NULL,
        [BrandId] bigint NULL,
        [UnitId] bigint NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Items] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Items_Brands_BrandId] FOREIGN KEY ([BrandId]) REFERENCES [Brands] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Items_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Items_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [Units] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [Receivings] (
        [Id] bigint NOT NULL IDENTITY,
        [PurchaseOrderId] bigint NOT NULL,
        [ReceivingDate] datetime2 NOT NULL,
        [Remarks] nvarchar(500) NULL,
        [PostedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Receivings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Receivings_PurchaseOrders_PurchaseOrderId] FOREIGN KEY ([PurchaseOrderId]) REFERENCES [PurchaseOrders] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [OpeningStockDetails] (
        [Id] bigint NOT NULL IDENTITY,
        [OpeningStockId] bigint NOT NULL,
        [ItemId] bigint NULL,
        [ItemCode] nvarchar(40) NULL,
        [ItemName] nvarchar(200) NULL,
        [Quantity] decimal(18,3) NULL,
        [Cost] decimal(18,3) NULL,
        [Sale] decimal(18,3) NULL,
        CONSTRAINT [PK_OpeningStockDetails] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OpeningStockDetails_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [Items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OpeningStockDetails_OpeningStocks_OpeningStockId] FOREIGN KEY ([OpeningStockId]) REFERENCES [OpeningStocks] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [PurchaseOrderDetails] (
        [Id] bigint NOT NULL IDENTITY,
        [PurchaseOrderId] bigint NOT NULL,
        [ItemId] bigint NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [Cost] decimal(18,3) NULL,
        [Sale] decimal(18,3) NULL,
        CONSTRAINT [PK_PurchaseOrderDetails] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PurchaseOrderDetails_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [Items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseOrderDetails_PurchaseOrders_PurchaseOrderId] FOREIGN KEY ([PurchaseOrderId]) REFERENCES [PurchaseOrders] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [Stocks] (
        [Id] bigint NOT NULL IDENTITY,
        [LocationId] bigint NOT NULL,
        [ItemId] bigint NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [Version] bigint NOT NULL,
        CONSTRAINT [PK_Stocks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Stocks_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [Items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Stocks_Locations_LocationId] FOREIGN KEY ([LocationId]) REFERENCES [Locations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [StockTransactions] (
        [Id] bigint NOT NULL IDENTITY,
        [LocationId] bigint NOT NULL,
        [ItemId] bigint NOT NULL,
        [MovementType] nvarchar(20) NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [PostedAt] datetime2 NOT NULL,
        [SourceId] bigint NOT NULL,
        CONSTRAINT [PK_StockTransactions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StockTransactions_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [Items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockTransactions_Locations_LocationId] FOREIGN KEY ([LocationId]) REFERENCES [Locations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [StockTransferDetails] (
        [Id] bigint NOT NULL IDENTITY,
        [StockTransferId] bigint NOT NULL,
        [ItemId] bigint NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        CONSTRAINT [PK_StockTransferDetails] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StockTransferDetails_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [Items] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockTransferDetails_StockTransfers_StockTransferId] FOREIGN KEY ([StockTransferId]) REFERENCES [StockTransfers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE TABLE [ReceivingDetails] (
        [Id] bigint NOT NULL IDENTITY,
        [ReceivingId] bigint NOT NULL,
        [PurchaseOrderDetailId] bigint NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [Cost] decimal(18,3) NULL,
        [Sale] decimal(18,3) NULL,
        CONSTRAINT [PK_ReceivingDetails] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReceivingDetails_PurchaseOrderDetails_PurchaseOrderDetailId] FOREIGN KEY ([PurchaseOrderDetailId]) REFERENCES [PurchaseOrderDetails] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReceivingDetails_Receivings_ReceivingId] FOREIGN KEY ([ReceivingId]) REFERENCES [Receivings] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Brands_Code] ON [Brands] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Categories_Code] ON [Categories] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Items_BrandId] ON [Items] ([BrandId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Items_CategoryId] ON [Items] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Items_Code] ON [Items] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Items_UnitId] ON [Items] ([UnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_OpeningStockDetails_ItemId] ON [OpeningStockDetails] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_OpeningStockDetails_OpeningStockId] ON [OpeningStockDetails] ([OpeningStockId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_OpeningStocks_MainLocationId] ON [OpeningStocks] ([MainLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrderDetails_ItemId] ON [PurchaseOrderDetails] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrderDetails_PurchaseOrderId] ON [PurchaseOrderDetails] ([PurchaseOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PurchaseOrders_PoNumber] ON [PurchaseOrders] ([PoNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrders_SupplierId] ON [PurchaseOrders] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ReceivingDetails_PurchaseOrderDetailId] ON [ReceivingDetails] ([PurchaseOrderDetailId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ReceivingDetails_ReceivingId] ON [ReceivingDetails] ([ReceivingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Receivings_PurchaseOrderId] ON [Receivings] ([PurchaseOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Stocks_ItemId] ON [Stocks] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Stocks_LocationId_ItemId] ON [Stocks] ([LocationId], [ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StockTransactions_ItemId] ON [StockTransactions] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StockTransactions_LocationId_ItemId_PostedAt] ON [StockTransactions] ([LocationId], [ItemId], [PostedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StockTransactions_MovementType_SourceId] ON [StockTransactions] ([MovementType], [SourceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StockTransferDetails_ItemId] ON [StockTransferDetails] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StockTransferDetails_StockTransferId] ON [StockTransferDetails] ([StockTransferId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StockTransfers_FromLocationId] ON [StockTransfers] ([FromLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StockTransfers_Status_RequestedAt] ON [StockTransfers] ([Status], [RequestedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StockTransfers_ToLocationId] ON [StockTransfers] ([ToLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Units_Code] ON [Units] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103035506_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261103035506_InitialCreate', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103040321_AddReceivingDraftStatus'
)
BEGIN
    DROP INDEX [IX_StockTransactions_MovementType_SourceId] ON [StockTransactions];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103040321_AddReceivingDraftStatus'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Receivings]') AND [c].[name] = N'PostedAt');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Receivings] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Receivings] ALTER COLUMN [PostedAt] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103040321_AddReceivingDraftStatus'
)
BEGIN
    ALTER TABLE [Receivings] ADD [IsPosted] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103040321_AddReceivingDraftStatus'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StockTransactions_MovementType_SourceId_LocationId] ON [StockTransactions] ([MovementType], [SourceId], [LocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103040321_AddReceivingDraftStatus'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261103040321_AddReceivingDraftStatus', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103041000_EnforceSingleMainLocation'
)
BEGIN
    CREATE UNIQUE INDEX IX_Locations_SingleMain
    ON dbo.Locations (IsMain)
    WHERE IsMain = 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103041000_EnforceSingleMainLocation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261103041000_EnforceSingleMainLocation', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    ALTER TABLE [Receivings] DROP CONSTRAINT [FK_Receivings_PurchaseOrders_PurchaseOrderId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    ALTER TABLE [ReceivingDetails] DROP CONSTRAINT [FK_ReceivingDetails_PurchaseOrderDetails_PurchaseOrderDetailId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Receivings]') AND [c].[name] = N'PurchaseOrderId');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Receivings] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Receivings] ALTER COLUMN [PurchaseOrderId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ReceivingDetails]') AND [c].[name] = N'PurchaseOrderDetailId');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [ReceivingDetails] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [ReceivingDetails] ALTER COLUMN [PurchaseOrderDetailId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    ALTER TABLE [Receivings] ADD [SupplierId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    ALTER TABLE [ReceivingDetails] ADD [ItemId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    CREATE INDEX [IX_Receivings_SupplierId] ON [Receivings] ([SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    CREATE INDEX [IX_ReceivingDetails_ItemId] ON [ReceivingDetails] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    ALTER TABLE [Receivings] ADD CONSTRAINT [FK_Receivings_PurchaseOrders_PurchaseOrderId] FOREIGN KEY ([PurchaseOrderId]) REFERENCES [PurchaseOrders] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    ALTER TABLE [Receivings] ADD CONSTRAINT [FK_Receivings_Suppliers_SupplierId] FOREIGN KEY ([SupplierId]) REFERENCES [Suppliers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    ALTER TABLE [ReceivingDetails] ADD CONSTRAINT [FK_ReceivingDetails_PurchaseOrderDetails_PurchaseOrderDetailId] FOREIGN KEY ([PurchaseOrderDetailId]) REFERENCES [PurchaseOrderDetails] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    ALTER TABLE [ReceivingDetails] ADD CONSTRAINT [FK_ReceivingDetails_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [Items] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    UPDATE PurchaseOrders
    SET Status = CASE
        WHEN Status = 'Fully Received' THEN 'Closed'
        ELSE 'Open'
    END
    WHERE Status IN ('Pending', 'Partially Received', 'Fully Received');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261103110000_AddDirectReceiving'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261103110000_AddDirectReceiving', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105102000_AddStockAdjustments'
)
BEGIN
    CREATE TABLE [StockAdjustments] (
        [Id] bigint NOT NULL IDENTITY,
        [LocationId] bigint NOT NULL,
        [RequestedById] bigint NOT NULL,
        [RequestedAt] datetime2 NOT NULL,
        [Reason] nvarchar(80) NOT NULL,
        [Remarks] nvarchar(500) NULL,
        [Status] nvarchar(30) NOT NULL,
        [ReviewedById] bigint NULL,
        [ReviewedAt] datetime2 NULL,
        [ReviewRemarks] nvarchar(500) NULL,
        [PostedById] bigint NULL,
        [PostedAt] datetime2 NULL,
        CONSTRAINT [PK_StockAdjustments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StockAdjustments_Locations_LocationId] FOREIGN KEY ([LocationId]) REFERENCES [Locations] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105102000_AddStockAdjustments'
)
BEGIN
    CREATE TABLE [StockAdjustmentDetails] (
        [Id] bigint NOT NULL IDENTITY,
        [StockAdjustmentId] bigint NOT NULL,
        [ItemId] bigint NOT NULL,
        [SystemQuantity] decimal(18,3) NOT NULL,
        [CountedQuantity] decimal(18,3) NOT NULL,
        CONSTRAINT [PK_StockAdjustmentDetails] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StockAdjustmentDetails_StockAdjustments_StockAdjustmentId] FOREIGN KEY ([StockAdjustmentId]) REFERENCES [StockAdjustments] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_StockAdjustmentDetails_Items_ItemId] FOREIGN KEY ([ItemId]) REFERENCES [Items] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105102000_AddStockAdjustments'
)
BEGIN
    CREATE INDEX [IX_StockAdjustments_LocationId] ON [StockAdjustments] ([LocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105102000_AddStockAdjustments'
)
BEGIN
    CREATE INDEX [IX_StockAdjustments_Status_RequestedAt] ON [StockAdjustments] ([Status], [RequestedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105102000_AddStockAdjustments'
)
BEGIN
    CREATE INDEX [IX_StockAdjustmentDetails_ItemId] ON [StockAdjustmentDetails] ([ItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105102000_AddStockAdjustments'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StockAdjustmentDetails_StockAdjustmentId_ItemId] ON [StockAdjustmentDetails] ([StockAdjustmentId], [ItemId]) WHERE [StockAdjustmentId] IS NOT NULL AND [ItemId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261105102000_AddStockAdjustments'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261105102000_AddStockAdjustments', N'10.0.14');
END;

COMMIT;
GO

\r\n