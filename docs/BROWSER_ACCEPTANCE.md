# Browser acceptance checks

The SQL Server CI job starts the actual ASP.NET Core app over local HTTPS after the disposable integration database tests. Test-only Playwright/Chromium is installed on the runner, not in the application. Screenshots contain synthetic fixture data only.

The browser suite exercises real Admin login, department stock and report filters, transfer quantity validation, adjustment quantity calculation, English/Arabic direction, four viewport widths (360/768/1024/1440), and denial of Location Manager sign-in in Admin-only mode. It checks document overflow; individual table scrolling is intentional. DepartmentUser login remains disabled. The suite is smoke coverage, not full visual certification or physical-device testing.

No production connection, real bank data, or import credentials are used. The source Excel import stays pending until required Arabic names, units, main branch, and mappings are confirmed. Oracle database integration continues independently; browser checks currently use SQL Server.
