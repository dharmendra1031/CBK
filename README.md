# CBK — Stock Transfer & Purchase Receiving

CBK is a new **ASP.NET Core** application for purchase orders, partial/full receiving, location-wise stock, and transfers from a single main warehouse to branch locations with admin approval.

## Source of truth

- **[Requirements / SRS](docs/SRS.md)** — functional scope, fields, workflows, validation and acceptance criteria.
- **[Architecture](docs/ARCHITECTURE.md)** — proposed ASP.NET Core project structure, data access, transaction boundaries, conventions and security.
- **[Delivery plan](docs/DELIVERY_PLAN.md)** — implementation order, checkpoints and remaining decisions.
- **[Legacy source snapshot](reference/legacy-mvc/)** — 294 sanitized legacy MVC source/report files preserved for reference (not new Core code).
- **[Legacy reference notes](docs/LEGACY_REFERENCE.md)** — how to use the old source safely.

Original requirements: [Stock_Transfer_SRS_Developer_2_Day (Google Docs)](https://docs.google.com/document/d/1rEBQUjV6qTLCPXloyEsxaRhYpnfv3zgXfiay0XJknoE/edit?usp=drivesdk).

## Core scope

1. Masters: locations (exactly one main location), suppliers, categories, brands, units and items.
2. Opening stock: entered for the main location.
3. Purchase orders: manually entered unique PO number, supplier selected at PO level, optional cost and sale prices.
4. Receiving: one PO can be received over several transactions; all received stock goes to the main location.
5. Transfers: main location → destination, pending approval → approved/rejected → executed by user.
6. Dashboard, stock/purchase/receiving/transfer reports and notification hooks.
7. Admin, User and Viewer roles.

**Critical inventory rule:** Creating or approving a transfer never moves stock. Only the user's successful **Transfer** action decreases main-location stock and increases destination stock in one database transaction.

## Planned stack

- ASP.NET Core MVC + Razor Views (single deployable web application on .NET 10).
- C#, Entity Framework Core, **SQL Server (default)**; **Oracle Database** as a separately configured, supported provider.
- ASP.NET Core Identity with numeric long keys and cookie authentication; role authorization on the server.
- English and Arabic fields, with RTL support where needed.
- RDLC-based reporting is a proposed implementation option; confirm rendering requirements before implementing reports.

## Engineering rules

- All database primary keys: **numeric auto-generated IDs (SQL Server BIGINT IDENTITY / Oracle NUMBER(19) identity / C# long)**. No UUID/GUID/public ID.
- Document numbers and business codes (for example `LOC001`, `0001`, manually entered PO numbers) are separate from primary keys.
- Keep controllers thin and move business transactions into focused services; no unnecessary repository, mediator or microservice layers.
- Use database constraints, validation and transactions for inventory correctness.
- Use one shared DbContext and domain model with provider selection through configuration; maintain separate SQL Server and Oracle migrations. Verify both engines independently.
- Keep code, naming and migrations straightforward for another developer to maintain.
- Do not commit secrets, database backups, keys, credentials, build output or user-specific files.

## Development branch progress

First ASP.NET Core implementation has been committed on the [`development`](https://github.com/dharmendra1031/CBK/tree/development) branch.

- Solution: [`CBK.slnx`](CBK.slnx) targeting .NET 10.
- Projects: `CBK.Web`, `CBK.Data`, `CBK.Migrations.SqlServer`, `CBK.Migrations.Oracle`.
- Implemented source: cookie login with numeric Identity keys, configurable SQL Server/Oracle EF Core providers, master entities, and basic Location/Supplier Create/Edit/List Razor screens.
- See [development setup](docs/DEVELOPMENT_SETUP.md) for restore, migrations and admin bootstrap commands.
- **Not yet verified:** .NET compilation, initial EF migrations, database integration tests, Oracle runtime support and other SRS modules. No migrations have been generated yet.

## Repository status

The legacy ASP.NET MVC source ZIP is **reference material, not this application's implementation**. The **294-file sanitized source snapshot** is now available under [`reference/legacy-mvc/`](reference/legacy-mvc/). The complete raw ZIP, private keys, credentials, packages and binaries have not been published. The new ASP.NET Core implementation is being developed separately under `src/` on the `development` branch.

## Out of scope for initial release

Barcode scanning, Excel import/export, WhatsApp, reorder automation, multi-level approvals, stock adjustment, advanced audit/analytics and mobile app. See the SRS for the complete Phase 2 list.
