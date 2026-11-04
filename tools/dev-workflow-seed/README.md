# Local CBKDev reset and workflow check

From the repository root, run:

```powershell
sqlcmd -S '(localdb)\MSSQLLocalDB' -d CBKDev -E -b -i tools/reset-cbkdev-business-data.sql
dotnet run --project tools/public-catalog-seed/PublicCatalogSeed.csproj
dotnet run --project tools/dev-workflow-seed/DevWorkflowSeed.csproj
```

The reset deletes all business tables, including the stock ledger, in one transaction. It also removes user location assignments because their old location IDs become invalid. Login users and roles remain so the application stays accessible. The catalog seed repopulates items and masters from the public source. The workflow seed creates a main location, branch, PO, two partial receipts and one direct receipt, then verifies posted stock and ledger totals. It refuses to run if transaction data already exists.
