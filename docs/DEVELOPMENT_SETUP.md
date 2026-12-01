# Development setup

## Branch and toolchain

- Work in `development` only. `main` is reserved for reviewed merges.
- Install .NET 10 SDK, EF Core CLI (`dotnet-ef` 10.0.x), and SQL Server.
- Default database is SQL Server; Oracle is an alternative provider, not a simultaneous second database.
- The project has no real credentials in source control.

## Restore and build

```powershell
dotnet restore CBK.slnx
dotnet build CBK.slnx --no-restore
```

## SQL Server setup

Provide `ConnectionStrings__SqlServer` with your development database connection string. The default LocalDB connection is intended for local Windows development.

```powershell
dotnet ef database update --project src/CBK.Migrations.SqlServer --startup-project src/CBK.Web --context AppDbContext -- --Database:Provider=SqlServer
```

SQL Server migrations are now committed. Apply them to a fresh **development/test** database only after reviewing the connection string and migration SQL. An isolated SQL Server 2022 CI job now applies the migrations and verifies core inventory transactions, without modifying a production database. End-to-end browser testing and production deployment checks remain outstanding. Keep Oracle migration history separate.

## Oracle setup (compatibility target)

The Oracle provider explicitly targets Oracle 19-compatible SQL and numeric booleans; CI uses an isolated Oracle Free 23 instance. This is a test target, not certification of a customer 19c installation. The initial migration must be reviewed and committed before deployment. The development workflow scaffolds it in CI when absent, adds a function-based single-main index, uploads the generated files for review, and runs the shared inventory tests against the isolated schema. SQL Server remains the default and its migration history is unchanged. RDLC PDF unit tests run on Windows because the renderer needs native Windows text shaping.

Provide a matching Oracle connection string via `ConnectionStrings__Oracle` and select `Database__Provider=Oracle`. Use the same entity model but separate Oracle migrations:

```powershell
dotnet ef migrations add InitialCreate --project src/CBK.Migrations.Oracle --startup-project src/CBK.Web --context AppDbContext --output-dir Migrations -- --Database:Provider=Oracle
dotnet ef database update --project src/CBK.Migrations.Oracle --startup-project src/CBK.Web --context AppDbContext -- --Database:Provider=Oracle
```

Oracle support requires an actual Oracle instance for validation. Do not mark it production-ready until the migrations and master operations have been tested there.

## Purchase order documents

PDF attachments are stored under `src/CBK.Web/Documents/PurchaseOrders/` in local development. Set `PurchaseOrderDocuments__Path` to use a different directory outside the web root. In deployed environments, use persistent storage and back it up along with the database so saved document references can be restored.

## Bootstrap first admin

Set the variables in your terminal or secret manager (do not commit them):

```powershell
$env:BootstrapAdmin__Email = "admin@example.com"
$env:BootstrapAdmin__Password = "<strong-password-set-locally>"
dotnet run --project src/CBK.Web
```

The bootstrap code creates the Admin, User and Viewer roles and one Admin user if credentials are provided. Remove those environment variables after initial provisioning; no default credentials are included in code.

For a local SQL Server database that needs direct manual provisioning, see the optional helper in [`tools/admin-setup`](../tools/admin-setup/README.md).

## Current scope

- Included: ASP.NET Core MVC/Identity with numeric keys, master screens, SQL Server EF migrations, backend purchase orders, opening stock drafts/posting, receiving, stock balance, transfer approval/execution and focused inventory transaction services.
- Verified in isolated SQL Server 2022 CI: migration application, PO duplication checks, opening stock posting, 40+60 partial receiving, retry safety, concurrent transfer execution, over-receiving rejection and the unique Main Location index. Not yet verified: browser end-to-end flows, production deployment, large-volume load testing and Oracle compatibility. Live dashboard, reports/PDF, SMS and Arabic auto-translation remain unfinished.
- SQL Server has a provider-specific filtered unique index migration for the single Main Location. Oracle still requires its own equivalent safeguard and compatibility testing.
- The bootstrap process assumes schema migrations have already been applied. Never enable runtime migrations in a shared production environment without a release plan.

## Master screens

Admin users can manage Categories, Brands, Units and Items in addition to Locations and Suppliers. Category and Brand codes are entered manually and normalized to uppercase. Item codes are unique; Category and Unit are required, Brand is optional, and no Supplier is attached to Item Master. Item list includes server-side search and paging (50 rows per page).

The app adds missing `CTN`, `PKT` and `PCS` units when it starts with a reachable database. Arabic auto-translation is not implemented: Arabic names are entered manually for now. For public Kuwait catalog records in the local `CBKDev` database, see [Public catalog seed](../tools/public-catalog-seed/README.md).
