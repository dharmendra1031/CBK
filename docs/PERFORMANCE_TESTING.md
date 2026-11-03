# Performance baseline

This is an **authenticated GET-only** HTTP benchmark, not a SQL Server integration test. It uses Node.js 20+ with no third-party packages.

## Prerequisites

1. Run CBK on a **local or dedicated staging server** with an applied database schema and a test Admin account. SQL Server migrations are committed and are exercised in isolated CI. Apply them to your dedicated staging database before a real throughput benchmark.
2. Populate a *test* database with representative data; for the planned load profile use around 50,000 Items, 10,000 Suppliers, a few Locations and Category/Brand/Unit records. Use proper numeric identity keys. Never populate a production database for this test.
3. Sign in with your own staging Admin account and obtain its temporary application auth cookie. Treat it as a secret: do not commit it, paste it into chat, or print it in logs.
4. Only use plain HTTP for localhost; remote test hosts must use HTTPS. Do not load test production.

## Run in PowerShell

From the repository root:

```powershell
$env:CBK_BASE_URL = "https://localhost:7001"
$env:CBK_COOKIE = "<staging-auth-cookie-header>"
$env:CBK_PATHS = "/Items?q=TEST,/Items?page=10,/Suppliers,/Locations"
$env:CBK_REQUESTS = "200"
$env:CBK_CONCURRENCY = "10"
node scripts/perf/benchmark.mjs
Remove-Item Env:CBK_COOKIE
```

Use 1, 10, then 25 concurrent requests, with identical data and paths, to compare changes. Each path receives three warmup requests and then the configured number of concurrent GETs. Redirects (including login), non-200 responses, network errors and timeouts are reported as failures; the script exits nonzero on failure.

Outputs: successful/failed counts, response-time p50/p95/p99 in milliseconds, and requests per second. Record server CPU, memory, SQL Server query timings and execution plans separately. Compare runs on equivalent hardware and database contents. This tool neither seeds data nor measures database-only execution times.

**Current status:** Benchmark utility tested against a mock local HTTP service only. Real CBK results with a migrated and seeded SQL Server instance are still pending.

## SQL Server query baseline (50,000 items)

The `CBK SQL Performance Baseline` GitHub workflow runs against an isolated temporary SQL Server 2022 container. It applies the committed EF Core migrations and seeds **50,000 items, 10,000 suppliers and 50,000 stock balances** using numeric identity IDs.

The benchmark executes the same main query shapes as the Item, Supplier and Location Stock list pages, with **100 query requests per scenario** at concurrency **1, 10 and 25**. It records p50/p95/p99 duration and completed queries per second. Every query validates its expected row count.

To repeat locally, provide `CBK_TEST_CONNECTION` for an empty, dedicated `CBKPerformance` database and run:

```powershell
dotnet run --project tests/CBK.PerformanceTests/CBK.PerformanceTests.csproj --configuration Release
```

**These are database-query timings, not authenticated HTTP timings.** Results depend on GitHub runner resources and SQL Server/container warmup; they are not guarantees for a production VPS. The standalone `scripts/perf/benchmark.mjs` remains the next step for measuring real browser-facing HTTP responses.

## First measured baseline (3 November 2026)

On a temporary GitHub-hosted SQL Server 2022 container with 50,000 Items, 10,000 Suppliers and 50,000 Stock rows, the first run showed these database-query p95 latencies:

| Query | 1 concurrent | 25 concurrent |
| --- | ---: | ---: |
| Items first page | 14.8 ms | 556.2 ms |
| Items page 10 | 2.3 ms | 66.3 ms |
| Item substring search | 283.1 ms | 3,292.5 ms |
| Location stock first page, sorting by Item Code | 60.5 ms | 1,904.5 ms |
| Suppliers first page | 3.0 ms | 36.1 ms |

[First measurement run](https://github.com/dharmendra1031/CBK/actions/runs/41579264845).

A second run compared candidate query shapes under the same generated data volume:

| Compared query | p95 with 1 concurrent | p95 with 25 concurrent |
| --- | ---: | ---: |
| Item substring search | 277.7 ms | 2,849.8 ms |
| Item code prefix search, using Code index | 1.4 ms | 13.2 ms |
| Location stock, sort by Item Code | 58.5 ms | 1,760.3 ms |
| Location stock, sort by (LocationId, ItemId) index | 10.2 ms | 132.6 ms |

[Query comparison run](https://github.com/dharmendra1031/CBK/actions/runs/41579574492).

**Implementation decision:** Item Master defaults to fast code-prefix search and offers an explicit `Code or name anywhere` mode to preserve full substring lookup. Stock list ordering uses `LocationId, ItemId`, backed by the existing unique index. Both choices were measured before changing production queries.

These figures come from separate GitHub runners and are **not** browser-load timings, not a before/after production benchmark, and not a latency SLA. Repeat a complete HTTP benchmark against the deployed application before choosing any performance guarantee.
