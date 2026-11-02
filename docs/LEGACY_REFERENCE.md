# CBK — Legacy ASP.NET MVC Reference

**Reference file:** `cvk.zip` (supplied 2026-11-02; about 82.6 MB compressed).  
**Purpose:** Understand existing POS terminology, workflows, layouts and reports. **Not** the source of the new ASP.NET Core application. The new [SRS](SRS.md) takes precedence.

## Inspection summary

ZIP archive inspection found:
- Older ASP.NET MVC project `POS.sln` / `POS/POS.csproj`.
- Controllers such as `InventoryController`, `InventoryModuleController`, `PurchaseController`, `SupplierController`, `StockReportController`, `ReportController`.
- A legacy EF/EDMX-style data model under `POS/Models/`.
- SQL Server scripts and stored procedures.
- RDLC files for purchase, inventory and transfer reporting, including Arabic variants.

Useful reference areas:
- `Controllers/InventoryModuleController.OpeningStock.cs`: opening stock behavior.
- `Controllers/PurchaseController.cs`: purchase UI and data flow.
- `Controllers/InventoryController.cs` / `InventoryModuleController.cs`: inventory workflow.
- `Controllers/StockReportController.cs`: stock report filters.
- `Reports/RptTransferDetails.rdlc` / `Reports/RptTransferSummary.rdlc`: transfer report layout.
- `Reports/RptPurchaseDetails.rdlc` / `Reports/RptPurchaseSummary.rdlc`: purchase report layout.

These are file-path references from the ZIP inventory, **not assertions that these components already satisfy the new SRS**.

## Security review before publishing source

The ZIP also includes:
- `POS/App_Data/private.key` and `public.key`;
- `POS/Web.config` and publish profiles;
- `*.user` files, compiled DLLs, executables and package archives;
- unrelated legacy application code and SQL maintenance scripts.

**Never publish the raw ZIP in the public CBK repository.** Any reference snapshot must be intentionally selected, credential- and customer-data-scrubbed, then reviewed before commit. Remove local deployment settings, private keys, secrets, real connection strings, server names, customer details and unused binaries. Exclude unsafe SQL scripts unless manually reviewed.

## Migration rules

- Reimplement necessary logic in idiomatic ASP.NET Core using the new SRS.
- Do not copy legacy `Web.config`, EDMX-generated model classes, legacy authentication, MVC 5 controllers or SQL Server-only data access into the new app.
- Any stock algorithm must be rechecked against approval/execution rules.
- Compare reports for useful fields/layout but revalidate datasets and renderer support.
- Keep reference files separate from `src/` if a sanitized copy is added later.

## Repository decision

The public repository now contains a **294-file sanitized, selected source snapshot** under [`reference/legacy-mvc/`](../reference/legacy-mvc/), including controllers, models, Razor views, custom JavaScript, stock/purchase/transfer RDLCs and selected SQL scripts. It is read-only reference material, not a runnable application. The full raw `cvk.zip` remains **uncommitted** because it contains private keys, deployment settings and unrelated binaries. One hardcoded legacy username/password condition was redacted before publication.
