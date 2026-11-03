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
dotnet ef migrations add InitialCreate --project src/CBK.Migrations.SqlServer --startup-project src/CBK.Web --context AppDbContext --output-dir Migrations -- --Database:Provider=SqlServer
dotnet ef database update --project src/CBK.Migrations.SqlServer --startup-project src/CBK.Web --context AppDbContext -- --Database:Provider=SqlServer
```

The first migrations have **not yet been generated**; run the commands using a .NET SDK or a build environment with database-provider packages available. Avoid running both providers' migrations against the same database.

## Oracle setup (compatibility target)

Provide a matching Oracle connection string via `ConnectionStrings__Oracle` and select `Database__Provider=Oracle`. Use the same entity model but separate Oracle migrations:

```powershell
dotnet ef migrations add InitialCreate --project src/CBK.Migrations.Oracle --startup-project src/CBK.Web --context AppDbContext --output-dir Migrations -- --Database:Provider=Oracle
dotnet ef database update --project src/CBK.Migrations.Oracle --startup-project src/CBK.Web --context AppDbContext -- --Database:Provider=Oracle
```

Oracle support requires an actual Oracle instance for validation. Do not mark it production-ready until the migrations and master operations have been tested there.

## Bootstrap first admin

Set the variables in your terminal or secret manager (do not commit them):

```powershell
$env:BootstrapAdmin__Email = "admin@example.com"
$env:BootstrapAdmin__Password = "<strong-password-set-locally>"
dotnet run --project src/CBK.Web
```

The bootstrap code creates the Admin, User and Viewer roles and one Admin user if credentials are provided. Remove those environment variables after initial provisioning; no default credentials are included in code.

## Current scope

- Included: ASP.NET Core MVC foundation, ASP.NET Core Identity numeric keys, EF Core dual-provider selection, Location, Supplier, Category, Brand, Unit and Item master screens, and master entity definitions.
- Not included yet: generated migrations, purchase order, receiving, stock, approvals, SMS, reports, automatic Arabic translation.
- Main-location validation currently exists in application transactions; a provider-specific database uniqueness safeguard is required before production use. Oracle does not support the EF Core `HasFilter` API, so enforce this with separate provider migrations.
- The bootstrap process assumes schema migrations have already been applied. Never enable runtime migrations in a shared production environment without a release plan.

## Master screens

Admin users can manage Categories, Brands, Units and Items in addition to Locations and Suppliers. Category and Brand codes are entered manually and normalized to uppercase. Item codes are unique; Category and Unit are required, Brand is optional, and no Supplier is attached to Item Master. Item list includes server-side search and paging (50 rows per page).

Unit Master starts empty until seeded or manually populated; create `CTN`, `PKT` and `PCS` as the SRS initial units. Arabic auto-translation is not implemented: Arabic names are entered manually for now.
