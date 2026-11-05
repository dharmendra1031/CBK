# CBK — Frontend Implementation Status

**Branch:** `development`  
**Frontend technology:** ASP.NET Core MVC / Razor Views, Bootstrap 5.3.8 (responsive grid, tables, forms), `theme.css` / `site.css`, and a small vanilla JavaScript row editor.  
**Database default:** SQL Server; Oracle compatibility remains a backend goal.  
**Scope:** UI-first development in accordance with [SRS](SRS.md).

## Implemented screens

| Module | Screens and UI |
| --- | --- |
| Login | Sign-in layout, validation messages |
| Dashboard | 11 live KPI counts, quick workflow links, process guidance |
| Locations | List, Create, Edit |
| Suppliers | List, Create, Edit |
| Categories | List, Create, Edit |
| Brands | List, Create, Edit |
| Units | List, Create, Edit |
| Items | List/search/pagination, Create, Edit |
| Opening Stock | List, New draft with optional item/quantity/cost/sale fields, add/remove lines |
| Purchase Orders | List, manual PO form, supplier section, order lines, add/remove lines |
| Purchase Receiving | List, PO lookup section, partial/full receiving line layout |
| Location Stock | Location/item/category filter layout, stock table |
| Stock Transfers | List, request form, approved transfer details/execution layout |
| Stock Adjustments | List, create counted-quantity voucher, Admin review/post, voucher details/print |
| Transfer Approvals | Admin queue, review/approve/reject layout |
| Reports | Seven live filtered reports with shared query and result view; PDF export pending |

## UI rules

- All new screens use the same sidebar, typography, spacing, cards, buttons, tables and form controls.
- Responsive layout supports desktop and narrow screens, with horizontally scrollable data tables and clear empty states.
- Required and optional fields are labelled; Arabic name inputs use right-to-left text direction.
- Roles are reflected in UI visibility and authorization attributes. Admin owns opening-stock entry and transfer approval.
- Backend-connected transaction screens are available for PO, opening stock, receiving, stock balance and transfer approval/execution. Dashboard figures and seven report tables now use live database data; PDF export remains pending.
- Create/order line add/remove interactions are implemented in `wwwroot/js/line-editor.js` without an external library.
- Stock transaction forms have server-side handlers and transaction services; an isolated SQL Server CI job has verified core postings and concurrent transfers. Browser end-to-end testing and PDF rendering remain pending.
- No sample data is presented as real inventory, prices, approvals or report figures.

## Frontend maintenance improvements (2026-11-03)

- Shared navigation moved to `Views/Shared/_SidebarNavigation.cshtml` without changing role rules; the main layout is now shorter and easier to maintain.
- PO and Opening Stock line editor reindexes remaining `Lines[n]` fields after a row is removed so ASP.NET Core's sequential collection binding is not interrupted.
- Category, Brand and Unit lists now use database-side search, `CountAsync`, and 25-row pagination instead of loading the complete table.
- Master search empty states distinguish no records from no matching results.
- CI checks JavaScript syntax with `node --check` in addition to the .NET Release build.
- These frontend refactors were initially build-only; SQL Server migrations and automated database tests were added later. Browser visual tests and Oracle compatibility remain pending.

## Bootstrap integration

- `_Layout.cshtml` loads locally vendored Bootstrap 5.3.8 CSS from `wwwroot/lib/bootstrap`, using the RTL build for Arabic. Assets are versioned with `asp-append-version` and include the MIT license.
- `theme.css` and `site.css` load afterwards so CBK's existing colors, sidebar and stock transaction forms remain stable.
- Bootstrap utilities and components are being adopted progressively. The dashboard uses Bootstrap's responsive grid; key tables and purchase/transfer inputs use Bootstrap styling.
- Bootstrap JavaScript is not loaded while the application uses its native dialog and small existing JavaScript helpers. This avoids an unused client dependency.
- Browser testing at mobile and desktop widths, in both English and Arabic, is still required.

## Work still needed before production

1. Deploy the CI-verified SQL Server migrations to a dedicated staging database after reviewing its connection and seed initial units.
2. Extend tests for concurrent receiving, large datasets and browser UI flows (core transfer concurrency is already verified in CI).
3. Verify dashboard and report interaction details in the browser and reconcile report totals.
4. Implement SMS delivery, notifications and reporting/PDF rendering.
5. Implement Arabic UI translations/auto-fill where agreed.
6. Validate role permissions, concurrency, retry protection, blank-field rules and cross-provider behavior.
7. Test actual form submission, empty/error/loading/validation states and both mobile and desktop on a deployed application.
8. Validate Oracle provider on an actual supported database instance.

## Definition of completion

**Screen coverage:** Implemented for all requested Phase 1 modules.  
**Interactive UI prototype:** Core stock operations, dashboard and report tables have server-backed data; PDF export remains pending.
**Backend-connected, production-ready frontend:** **Not complete** until database connections, validation and transaction flows are implemented and tested.

Never interpret a passing GitHub compile job alone as successful database or end-to-end UI testing.
