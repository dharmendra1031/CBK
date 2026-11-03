using System.Collections.Concurrent;
using System.Data;
using System.Diagnostics;
using CBK.Data.Data;
using CBK.Data.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

const int itemCount = 50_000;
const int supplierCount = 10_000;
const int requestsPerScenario = 100;

var connection = Environment.GetEnvironmentVariable("CBK_TEST_CONNECTION")
    ?? throw new InvalidOperationException("CBK_TEST_CONNECTION is required.");

var connectionBuilder = new SqlConnectionStringBuilder(connection);
if (!connectionBuilder.InitialCatalog.Equals("CBKPerformance", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Performance tests require the isolated CBKPerformance database.");

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlServer(connection, sql => sql.MigrationsAssembly("CBK.Migrations.SqlServer"))
    .Options;

await WaitForSqlServer();
await using (var db = new AppDbContext(options))
{
    await db.Database.MigrateAsync();
    if (await db.Items.AnyAsync() || await db.Suppliers.AnyAsync())
        throw new InvalidOperationException("Performance database must be empty.");

    var main = new Location
    {
        EnglishName = "Performance Main",
        ArabicName = "Performance Main",
        IsMain = true
    };
    var category = new Category
    {
        Code = "PERF", EnglishName = "Performance", ArabicName = "Performance"
    };
    var unit = new Unit { Code = "PCS", Name = "Pieces" };
    db.AddRange(main, category, unit);
    await db.SaveChangesAsync();

    await SeedAsync("Items", itemCount, table =>
    {
        table.Columns.Add("Code", typeof(string));
        table.Columns.Add("EnglishName", typeof(string));
        table.Columns.Add("CategoryId", typeof(long));
        table.Columns.Add("UnitId", typeof(long));
        table.Columns.Add("IsActive", typeof(bool));

        for (var i = 1; i <= itemCount; i++)
            table.Rows.Add($"PERF-{i:D6}", $"Performance Item {i:D6}", category.Id, unit.Id, true);
    });

    await SeedAsync("Suppliers", supplierCount, table =>
    {
        table.Columns.Add("EnglishName", typeof(string));
        table.Columns.Add("ArabicName", typeof(string));
        table.Columns.Add("IsActive", typeof(bool));

        for (var i = 1; i <= supplierCount; i++)
            table.Rows.Add($"Supplier {i:D5}", $"Supplier {i:D5}", true);
    });

    await using var command = db.Database.GetDbConnection().CreateCommand();
    await db.Database.OpenConnectionAsync();
    command.CommandText = """
        INSERT INTO [Stocks] ([LocationId], [ItemId], [Quantity], [Version])
        SELECT @location, [Id], 20.000, 1 FROM [Items];
        """;
    var parameter = command.CreateParameter();
    parameter.ParameterName = "@location";
    parameter.Value = main.Id;
    command.Parameters.Add(parameter);
    await command.ExecuteNonQueryAsync();
    await db.Database.CloseConnectionAsync();
}

Console.WriteLine($"SEEDED: {itemCount:N0} Items, {supplierCount:N0} Suppliers and {itemCount:N0} Stock balances.");

var scenarios = new (string Name, Func<AppDbContext, Task> Query)[]
{
    ("Items first page", async db =>
    {
        var count = await db.Items.AsNoTracking().CountAsync();
        var rows = await db.Items.AsNoTracking()
            .OrderBy(x => x.Code).Take(50)
            .Select(x => new
            {
                x.Id, x.Code, x.EnglishName, x.ArabicName,
                Category = x.Category.EnglishName,
                Brand = x.Brand != null ? x.Brand.EnglishName : null,
                Unit = x.Unit.Code, x.IsActive
            }).ToListAsync();
        Check(count == itemCount && rows.Count == 50, "Item page query returned wrong rows.");
    }),
    ("Items page 10", async db =>
    {
        var rows = await db.Items.AsNoTracking()
            .OrderBy(x => x.Code).Skip(450).Take(50)
            .Select(x => new { x.Id, x.Code, x.EnglishName }).ToListAsync();
        Check(rows.Count == 50, "Item page 10 returned wrong rows.");
    }),
    ("Items substring search", async db =>
    {
        var filtered = db.Items.AsNoTracking().Where(x =>
            x.Code.Contains("15000") || x.EnglishName.Contains("15000"));
        var count = await filtered.CountAsync();
        var rows = await filtered.OrderBy(x => x.Code).Take(50)
            .Select(x => new { x.Id, x.Code }).ToListAsync();
        Check(count > 0 && rows.Count > 0, "Item search returned no matches.");
    }),
    ("Location stock first page", async db =>
    {
        var filtered = db.Stocks.AsNoTracking().Where(x => x.Quantity > 0);
        var count = await filtered.CountAsync();
        var rows = await filtered.OrderBy(x => x.LocationId).ThenBy(x => x.Item.Code)
            .Take(50)
            .Select(x => new
            {
                x.ItemId, x.Item.Code, x.Item.EnglishName,
                Category = x.Item.Category.EnglishName,
                Location = x.Location.EnglishName,
                Unit = x.Item.Unit.Code, x.Quantity
            }).ToListAsync();
        Check(count == itemCount && rows.Count == 50, "Stock page query returned wrong rows.");
    }),
    ("Items code prefix search", async db =>
    {
        var filtered = db.Items.AsNoTracking().Where(x => x.Code.StartsWith("PERF-015"));
        var count = await filtered.CountAsync();
        var rows = await filtered.OrderBy(x => x.Code).Take(50)
            .Select(x => new { x.Id, x.Code }).ToListAsync();
        Check(count == 1_000 && rows.Count == 50, "Indexed code prefix search returned wrong rows.");
    }),
    ("Location stock indexed ordering", async db =>
    {
        var filtered = db.Stocks.AsNoTracking().Where(x => x.Quantity > 0);
        var count = await filtered.CountAsync();
        var rows = await filtered.OrderBy(x => x.LocationId).ThenBy(x => x.ItemId)
            .Take(50)
            .Select(x => new
            {
                x.ItemId, x.Item.Code, x.Item.EnglishName,
                Category = x.Item.Category.EnglishName,
                Location = x.Location.EnglishName,
                Unit = x.Item.Unit.Code, x.Quantity
            }).ToListAsync();
        Check(count == itemCount && rows.Count == 50, "Indexed stock page returned wrong rows.");
    }),
    ("Suppliers first page", async db =>
    {
        var count = await db.Suppliers.AsNoTracking().CountAsync();
        var rows = await db.Suppliers.AsNoTracking().OrderBy(x => x.Id).Take(25)
            .Select(x => new { x.Id, x.EnglishName }).ToListAsync();
        Check(count == supplierCount && rows.Count == 25, "Supplier page query returned wrong rows.");
    })
};

foreach (var scenario in scenarios)
{
    await using (var warmup = new AppDbContext(options))
    {
        for (var i = 0; i < 3; i++)
            await scenario.Query(warmup);
    }

    foreach (var concurrency in new[] { 1, 10, 25 })
    {
        var timings = new double[requestsPerScenario];
        var next = -1;
        var total = Stopwatch.StartNew();

        async Task Worker()
        {
            await using var db = new AppDbContext(options);
            while (true)
            {
                var index = Interlocked.Increment(ref next);
                if (index >= requestsPerScenario)
                    break;

                var start = Stopwatch.GetTimestamp();
                await scenario.Query(db);
                timings[index] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            }
        }

        await Task.WhenAll(Enumerable.Range(0, concurrency).Select(_ => Worker()));
        total.Stop();
        Array.Sort(timings);

        double Percentile(double p) => Math.Round(timings[(int)Math.Ceiling(timings.Length * p) - 1], 1);
        Console.WriteLine(
            $"RESULT | {scenario.Name} | concurrency={concurrency} | " +
            $"requests={requestsPerScenario} | p50={Percentile(0.5):F1}ms | " +
            $"p95={Percentile(0.95):F1}ms | p99={Percentile(0.99):F1}ms | " +
            $"rps={requestsPerScenario / total.Elapsed.TotalSeconds:F1}");
    }
}

static void Check(bool result, string message)
{
    if (!result) throw new InvalidOperationException(message);
}

async Task WaitForSqlServer()
{
    var admin = new SqlConnectionStringBuilder(connection) { InitialCatalog = "master", ConnectTimeout = 3 };
    for (var i = 0; i < 45; i++)
    {
        try
        {
            await using var sql = new SqlConnection(admin.ConnectionString);
            await sql.OpenAsync();
            return;
        }
        catch (SqlException)
        {
            await Task.Delay(2000);
        }
    }
    throw new InvalidOperationException("SQL Server did not become ready.");
}

async Task SeedAsync(string tableName, int count, Action<DataTable> fill)
{
    using var table = new DataTable();
    fill(table);
    Check(table.Rows.Count == count, "Incorrect seed count.");

    await using var sql = new SqlConnection(connection);
    await sql.OpenAsync();
    using var bulk = new SqlBulkCopy(sql, SqlBulkCopyOptions.TableLock, null)
    {
        DestinationTableName = "[" + tableName + "]",
        BatchSize = 2_000,
        BulkCopyTimeout = 120
    };
    foreach (DataColumn column in table.Columns)
        bulk.ColumnMappings.Add(column.ColumnName, column.ColumnName);
    await bulk.WriteToServerAsync(table);
}
