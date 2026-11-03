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
