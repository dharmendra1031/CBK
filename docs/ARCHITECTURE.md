# CBK — Architecture

**Status:** Frontend implementation on `development`; .NET build verified, database migrations and runtime tests pending  
**Application:** ASP.NET Core MVC / Razor Views, .NET 10, C#, EF Core  
**Database:** **SQL Server is default; Oracle Database is an alternative supported provider**  
**Source:** [SRS](SRS.md)

## 1. Design goals

Build one maintainable web application. Keep the core rules independent of SQL Server and Oracle, but do not introduce an unnecessary generic database or service framework.

- One MVC application, server-rendered UI, normal HTML forms, small JavaScript enhancements where useful.
- Feature-oriented naming and focused services for inventory transactions.
- EF Core `DbContext` used directly in services and simple controllers; no generic repositories, MediatR/CQRS, duplicated unit-of-work, microservices or artificial abstraction layers.
- Same domain model, controllers, services, validation and reports for both databases.
- SQL Server first for development and deployment. Validate Oracle with its own schema and integration tests before claiming production support.

## 2. Current solution structure (development)

\`\`\`text
CBK.slnx
src/
  CBK.Data/
    Models/                 # Entities and numeric Identity types
    Data/AppDbContext.cs    # Shared EF Core model
  CBK.Web/
    Controllers/            # Account, Home, Locations, Suppliers
    ViewModels/             # Forms
    Views/                  # Razor pages
    wwwroot/css/
    Program.cs
    appsettings.json
  CBK.Migrations.SqlServer/ # Provider-specific migration assembly
  CBK.Migrations.Oracle/    # Provider-specific migration assembly
docs/
  DEVELOPMENT_SETUP.md
tools/
  admin-setup/               # Optional local SQL Server admin helper
reference/legacy-mvc/        # Historical source only
\`\`\`

Keep this as a small MVC application with a shared data model; create remaining services and screens as each SRS module is implemented. The migration assemblies exist but have no generated migration files yet.

## 3. Provider selection

Use environment-specific configuration to select the database provider at startup. A deployed instance uses **one provider at a time** (SQL Server OR Oracle). Supporting both does not mean simultaneously writing to both.

Example configuration structure (placeholder keys only; never commit real passwords):

```json
{
  "Database": {
    "Provider": "SqlServer"
  },
  "ConnectionStrings": {
    "SqlServer": "",
    "Oracle": ""
  }
}
```

Startup registration (implementation sketch, not yet committed application code):

```csharp
var provider = builder.Configuration["Database:Provider"];

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (string.Equals(provider, "Oracle", StringComparison.OrdinalIgnoreCase))
    {
        options.UseOracle(
            builder.Configuration.GetConnectionString("Oracle"),
            sql => sql.MigrationsAssembly("CBK.Migrations.Oracle"));
    }
    else if (string.Equals(provider, "SqlServer", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlServer(
            builder.Configuration.GetConnectionString("SqlServer"),
            sql => sql.MigrationsAssembly("CBK.Migrations.SqlServer"));
    }
    else
    {
        throw new InvalidOperationException("Unsupported database provider.");
    }
});
```

Keep provider names and migrations assembly names centralized and consistent. Pin provider packages to versions verified for the selected EF Core and .NET versions. Oracle compatibility must be tested against the **actual customer Oracle version**; do not assume SQL Server migrations will run on Oracle.

## 4. Identity, IDs and database mappings

- Every table has a numeric, auto-increment primary key mapped to C# `long`. **Never use UUID/GUID for IDs.**
- SQL Server: `BIGINT IDENTITY`; Oracle: `NUMBER(19)` identity or equivalent generated numeric key (configured by the Oracle EF provider).
- ASP.NET Core Identity, if used: numeric `long` user and role keys as well. No generated GUID identity keys.
- Business codes such as `LOC001` and supplier `0001` are display identifiers, not primary keys. Manually entered `PONo` is unique but is not a primary key.
- Configure max string lengths, required fields, indexes, decimal precision and relationships explicitly in EF Core configurations; keep provider-specific changes isolated.
- Inventory quantities and prices use `decimal`, not floating point. Define a consistent precision/scale that works for both providers (e.g. quantities `decimal(18,3)`, monetary values `decimal(18,3)` pending business confirmation).
- Model creation timestamps consistently, preferably UTC; convert to local time only at presentation/reporting boundaries.
- Avoid database-specific SQL in controllers and business services. If a provider-specific SQL expression, function-based index or reporting query is necessary, isolate it and cover both providers with tests.

## 5. Tables and key relationships

Use the tables in [SRS](SRS.md). Key relationships:

- `Item` -> `Category`, optional `Brand`, `Unit`. **No SupplierId on Item**.
- `PurchaseOrder` -> `Supplier`, details -> `Item`.
- `Receiving` -> `PurchaseOrder`, details -> corresponding PO detail and Item.
- `Stock`: unique `(LocationId, ItemId)`, Qty and application-managed `Version` for concurrency detection.
- `StockTransaction`: audit of posted `OPENING`, `RECEIVING`, `TRANSFER_OUT`, `TRANSFER_IN` movements with source reference IDs.
- `StockTransfer`: source, destination, requestor, approver, status, timestamps; details identify item and qty.

At most one Main Location is allowed. Enforce this in business validation under a transaction and with provider-specific database protection where feasible (SQL Server filtered uniqueness; Oracle equivalent function-based constraint/index), rather than relying only on UI checks.

## 6. Posting and transaction rules

Never use controller-level increments/decrements without a transaction.

### Opening stock
- Allow saving incomplete entry as **draft** per SRS. Do not affect `Stock` until Item and Quantity are valid and user posts the entry.

### Receiving
- Loading a PO does not move stock.
- Each posted Receiving increases Main Location stock and writes `RECEIVING` transaction rows exactly once.
- Multiple receiving entries for a PO are supported. Aggregate received quantities per PO detail for partial/full statuses.
- Use one DB transaction to create receiving records, post stock, add ledger rows and update PO status.

### Transfer lifecycle
```text
Pending Approval -> Approved -> Transferred
                 -> Rejected
```

- Request: save header/lines; no stock movement.
- Approve/Reject: record decision and notification intent; no stock movement.
- Execute: check `Approved`, validate current Main stock, and atomically debit source, credit destination, add ledger entries and set `Transferred`.
- A retry of Execute on `Transferred` must not move quantity again.
- Prevent negative stock and double-posting under concurrent requests. Use transaction plus an application-managed numeric concurrency version/token on stock rows, database uniqueness/idempotency constraints and a deliberate retry/conflict response. **Do not rely on a SQL Server-only rowversion column**.
- Test transfer race conditions in **both** database engines before enabling Oracle deployments.

## 7. Validation and security

- Use standard model validation for required fields, but rely on database constraints for uniqueness.
- Restrict Admin-only master changes and approval actions through server-side authorization policies.
- Transfer execution requires an authorized role and an Approved transfer.
- Use safe EF parameterization; do not concatenate SQL from request values.
- SQL Server and Oracle connections are read from protected deployment configuration (environment variables/secret store), not committed source.
- Protect form writes using ASP.NET Core antiforgery.
- Avoid storing complete personally identifiable user inputs in logs. Keep operational errors diagnosable.

## 8. Localization

- Store English and Arabic names as separately editable fields.
- Provide an Arabic translation suggestion/auto-fill only after the translation approach is agreed; always allow correction.
- UI should support Arabic RTL where required.
- Use Unicode fonts and test right-to-left PDF/report output.

## 9. Reports

SRS requires seven reports. Build provider-neutral report models from LINQ queries for both SQL Server and Oracle where practical. Design printable output with consistent headings, filters, totals, Arabic support and no duplicate aggregates.

RDLC is a reference format in the legacy project, **not yet a guaranteed renderer** for the new .NET version. Verify the report engine/runtime before committing to it. Report data must reconcile to posted StockTransaction rows.

## 10. Notifications

An `INotificationService`/provider adapter is sufficient; keep the interface small. Sending SMS is not part of the DB transaction. Record notification intent transactionally when necessary, then deliver with retry/error tracking. No SMS provider credentials in Git.

## 11. Deployment and tests

- SQL Server deployment is the first supported runtime target.
- Maintain independent SQL Server and Oracle migration histories and apply the correct provider's migrations to its own database.
- Tests: master validation, nullable Cost/Sale, partial receiving, no stock change on pending/approved/rejected, executed transfer exactly once, insufficient stock, concurrent transfers, role access, cross-provider schema/queries and reports.
- Test SQL Server integration first, then rerun provider compatibility tests against the actual target Oracle server.
- Never assume Oracle support is complete just because `UseOracle` is configured.

## Performance guardrails

- **List screens:** filter and page on the server before materializing results. Default 25 rows for masters and 50 for Item Master; project only displayed columns. Keep `AsNoTracking()` for read-only queries.
- **Indexes:** retain unique indexes on business codes; with transactional schema, design and measure indexes for stock balances by (LocationId, ItemId), PO receiving lines, transfer status/date and stock ledger searches. Do not add speculative indexes without measuring actual queries.
- **Search:** use bounded server-side queries and measure case-insensitive text searches against real SQL Server and Oracle schemas. Prefix/exact code search and seek pagination can replace general substring/offset searches if data volume warrants.
- **Static assets:** cache only versioned CSS/JavaScript for one year; `asp-append-version` changes the URL when the file changes. Do not publicly cache authenticated HTML or user-specific responses.
- **Inventory posting:** use short database transactions, set-based reads where safe and concurrency/idempotency protection. Never compromise stock correctness to save milliseconds.
- **Profiling:** record p50/p95 response times, SQL execution plans, rows fetched, CPU, memory and error rates for representative volumes (50,000 items, 10,000 suppliers and concurrent receiving/transfer requests). Compare against the pre-optimization baseline before claiming speed improvements.
- **Validation:** compile and JavaScript syntax CI do not measure runtime performance. Test with the actual database, web host, concurrency and realistic record counts.

## 12. Non-goals

No separate microservice architecture, generic persistence framework, extra front-end SPA or unnecessary projects/modules unless business requirements change.

## 13. Decisions to confirm

- Customer's Oracle server version and licensing/environment.
- SMS provider.
- Arabic translation service.
- Printing/PDF engine.
- Unit conversion (CTN/PKT/PCS) and low-stock rule.
