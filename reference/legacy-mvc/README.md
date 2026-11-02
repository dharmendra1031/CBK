# Legacy ASP.NET MVC source — read-only reference

This folder contains a **sanitized selection of 294 text-based source files** from the user-supplied `cvk.zip` (2026-11-02). It is **not** the new CBK application and **not** a supported build/deployment of the legacy POS.

## What is included

- `POS/Controllers/`: 27 application controllers, including inventory, opening stock, purchasing and stock reports.
- `POS/Models/`: 83 model and EF/EDMX reference files.
- `POS/Views/`: 95 Razor views.
- `POS/CustomJs/`: 18 custom JavaScript files.
- `POS/Reports/`: 23 relevant RDLC report definitions (purchase, stock, inventory and transfer).
- `POS/Database/`: 9 non-destructive SQL scripts.
- Additional application helpers, resources, middleware, repository code, and selected historical SQL procedure scripts.
- Legacy `POS.sln` and `POS/POS.csproj` are included for historical project structure.

The source includes legacy application behavior unrelated to the new SRS. For the new project, use [the current SRS](../../docs/SRS.md) as the business requirement and [the architecture](../../docs/ARCHITECTURE.md) as the engineering baseline.

## Intentionally excluded

- Private/public key files, credentials/configuration backups and deployment/publish settings.
- NuGet `packages/`, DLL/EXE/PDB, generated build output and other third-party binaries.
- Images, fonts, nonessential scripts, and unrelated RDLC report templates.
- Destructive data-cleanup/deletion scripts and a legacy contact page containing personal contact details.

A hardcoded legacy username/password condition in `POS/Controllers/DashboardController.cs` was replaced with redacted placeholders before publication. **Do not reintroduce it.** Other legacy authentication, database and authorization patterns must be treated as untrusted and redesigned for modern ASP.NET Core.

## How to use this reference

1. Identify the relevant old MVC controller and view.
2. Understand the business behavior and fields, especially stored procedure parameters.
3. Compare it with the new SRS. **Do not copy old logic blindly.**
4. Reimplement in the new ASP.NET Core application with one shared domain model compatible with SQL Server and Oracle.
5. Write correctness tests for partial receiving, transfer approval, stock movements, duplicate prevention, and concurrency.

**Legacy SQL scripts are for reference only and must never be run against production databases without review.**

## Important source limitations

The reference snapshot is intentionally **not a complete runnable legacy project**. Files excluded for security or because they are build artifacts may be necessary to reproduce the old environment. The provided ZIP should be retained privately if a full historical copy is ever needed.

The new ASP.NET Core implementation belongs in `src/` and uses numeric auto-increment IDs. Legacy GUIDs or SQL Server-only code shown here are **not** design requirements for the new project.
