# CBK — Implementation Plan

**Primary database:** SQL Server  
**Second supported provider:** Oracle Database  
**Application:** ASP.NET Core MVC / EF Core (single deployable application)  
**Reference:** [SRS](SRS.md) | [Architecture](ARCHITECTURE.md)

The original SRS describes a 2-day core schedule. That sequence is used for prioritization, not as a guarantee of implementation or test time.

## Work sequence

### Stage 0 — Baseline (documentation)
- [x] Record the original SRS in GitHub.
- [x] Record the default SQL Server + optional Oracle requirement.
- [x] Define architecture and conventions.
- [x] Identify the legacy ASP.NET MVC ZIP as reference only.
- [ ] Check legacy reference files for relevant inventory/receiving/transfer/reporting behavior before reusing business rules.
- [ ] Confirm Oracle version, SMS provider, report renderer, Arabic translation, and opening-stock draft behavior.

### Frontend-first pass — Phase 1 screen coverage
- [x] Responsive shared layout, role-appropriate navigation and login UI.
- [x] Masters: Location, Supplier, Category, Brand, Unit and Item screens.
- [x] Dashboard: 11 KPI card layouts and quick workflow links.
- [x] Opening Stock form, item row editor and list.
- [x] Purchase Order form with manually entered PO No, supplier section and dynamic lines.
- [x] Partial/Full Receiving input layout and receiving list.
- [x] Location Stock overview and filters.
- [x] Transfer Request, Admin Approval and execution/detail layouts.
- [x] Unified Reports page with all seven SRS report filter views.
- [ ] Bind all workflow UI to real backend/data services and complete runtime UI tests.
- [ ] Complete Arabic UI translation and actual print/PDF rendering.

See [Frontend Status](FRONTEND_STATUS.md). Stock-moving buttons intentionally remain disabled in UI preview mode.

### Stage 1 — Solution and database
- [x] Create ASP.NET Core MVC solution with minimal folders (build not yet verified).
- [x] Add initial EF Core master mappings and numeric long IDs (runtime test pending).
- [ ] SQL Server provider configured; initial migrations still pending.
- [ ] Oracle provider configured; **independent migrations** still pending.
- [x] Implement login/roles with numeric long IDs (database test pending).
- [ ] Cross-provider schema smoke tests.

### Stage 2 — Masters
- [ ] Location master Create/Edit/List implemented; migrations, database constraint and tests pending.
- [ ] Supplier master Create/Edit/List implemented; migrations and tests pending.
- [x] Category, Brand and Unit Create/Edit/List screens and input validation; database runtime tests pending.
- [x] Item Create/Edit/List with required Category/Unit, optional Brand, unique code, and no Supplier field; database runtime tests pending.
- [x] English/Arabic master fields and server-side input validation; automatic Arabic translation remains pending.

### Stage 3 — Purchasing and inventory
- [ ] Opening stock drafts and posting.
- [ ] Purchase order with manually entered unique PO No.
- [ ] Optional Cost/Sale values (store NULL, not implicit zero).
- [ ] Receiving with partial/full quantities.
- [ ] Main location stock and transaction ledger.
- [ ] Reconciliation and concurrency tests.

### Stage 4 — Transfer approval
- [ ] User creates Pending Approval request without stock changes.
- [ ] Admin approval / rejection (without stock changes).
- [ ] User executes Approved transfer with revalidation.
- [ ] One atomic debit + credit + ledger update + status change.
- [ ] Duplicate and concurrent execution tests on SQL Server and Oracle.
- [ ] SMS notification service integration.

### Stage 5 — Dashboard, reports and delivery
- [ ] Dashboard KPI cards with confirmed calculation rules.
- [ ] Seven SRS reports with date/location/item/status filters.
- [ ] Arabic RTL and printable/PDF output verification.
- [ ] Role-based permission tests.
- [ ] SQL Server deployment; Oracle compatibility deployment/test.
- [ ] Regression checks of existing completed flows.

## Quality gate for each feature

1. Meets SRS and UI validation.
2. Primary key is database-generated numeric `long`.
3. Server-side authorization and database constraints are present.
4. No duplicate posted stock movement on retries.
5. SQL Server integration test passes.
6. Oracle provider mapping/query/migration compatibility test passes before declaring Oracle-supported.
7. No secrets, build artifacts, private keys, local backups, or `*.user` files in commits.

## Decisions currently fixed

- New app, not an in-place migration of the legacy MVC 5 POS application.
- SQL Server is the primary/default database; Oracle is selectable per deployment.
- Business services, entities and controllers remain provider neutral.
- Separate migrations per database provider.
- One main warehouse; transfers only from that warehouse.
- Approved does not mean Transferred; stock moves on explicit execution only.
- All database IDs numeric auto-increment; UUID/GUID is prohibited.
- Prefer minimal production-style code over speculative abstractions.

## Blockers and clarification targets

- Supported Oracle Database version and access to a test schema.
- Arabic name auto-fill approach.
- SMS gateway and recipients.
- Report rendering requirement: RDLC compatibility vs another supported PDF renderer.
- Unit conversion and low-stock definitions.
- Business handling of incomplete opening stock and over-receiving.
