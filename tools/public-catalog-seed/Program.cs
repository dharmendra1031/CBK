using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using CBK.Data.Data;
using CBK.Data.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

const string source = "https://hsquarekuwait.com";
const string connection = "Server=(localdb)\\MSSQLLocalDB;Database=CBKDev;Trusted_Connection=True;TrustServerCertificate=True";

if (!new SqlConnectionStringBuilder(connection).InitialCatalog.Equals("CBKDev", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("This seed is limited to the CBKDev database.");

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("CBKDevCatalogSeed/1.0");

async Task<List<JsonNode>> FetchPages(string path, string key, int pages)
{
    var result = new List<JsonNode>();
    for (var page = 1; page <= pages; page++)
    {
        var json = JsonNode.Parse(await http.GetStringAsync($"{source}/{path}.json?limit=250&page={page}"))!;
        result.AddRange(json[key]!.AsArray().Where(x => x is not null).Select(x => x!));
    }
    return result;
}

var englishProducts = await FetchPages("products", "products", 4);
var arabicProducts = (await FetchPages("ar/products", "products", 4))
    .ToDictionary(x => x["id"]!.GetValue<long>());
var englishCollections = await FetchPages("collections", "collections", 2);
var arabicCollections = (await FetchPages("ar/collections", "collections", 2))
    .ToDictionary(x => x["handle"]!.GetValue<string>(), StringComparer.OrdinalIgnoreCase);

var collections = englishCollections
    .Where(x => arabicCollections.ContainsKey(x["handle"]!.GetValue<string>()))
    .Select(x => new CatalogName(
        x["handle"]!.GetValue<string>(),
        x["title"]!.GetValue<string>().Trim(),
        arabicCollections[x["handle"]!.GetValue<string>()]["title"]!.GetValue<string>().Trim()))
    .Where(x => x.English.Length <= 150 && x.Arabic.Length <= 150 && HasArabic(x.Arabic))
    .ToList();
var byTitle = collections.GroupBy(x => x.English, StringComparer.OrdinalIgnoreCase)
    .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);
var byHandle = collections.ToDictionary(x => x.Handle, StringComparer.OrdinalIgnoreCase);

var brandsHtml = await http.GetStringAsync($"{source}/pages/brands");
var brandHandles = Regex.Matches(brandsHtml, "href=\"/collections/([^\"]+)\"")
    .Select(x => x.Groups[1].Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
var brands = collections.Where(x => brandHandles.Contains(x.Handle))
    .OrderByDescending(x => x.English.Length).ToList();

var rows = new List<CatalogItem>();
var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
foreach (var product in englishProducts)
{
    var id = product["id"]!.GetValue<long>();
    if (!arabicProducts.TryGetValue(id, out var arabic)) continue;
    var sku = product["variants"]?.AsArray().FirstOrDefault()?["sku"]?.GetValue<string>()?.Trim();
    var name = product["title"]?.GetValue<string>()?.Trim();
    var arabicName = arabic["title"]?.GetValue<string>()?.Trim();
    if (string.IsNullOrWhiteSpace(sku) || sku.Length > 40 || !seenSkus.Add(sku) ||
        string.IsNullOrWhiteSpace(name) || name.Length > 200 ||
        string.IsNullOrWhiteSpace(arabicName) || arabicName.Length > 200 || !HasArabic(arabicName)) continue;

    var productType = product["product_type"]?.GetValue<string>()?.Trim();
    CatalogName? category = null;
    if (!string.IsNullOrWhiteSpace(productType)) byTitle.TryGetValue(productType, out category);
    if (category is null)
    {
        var tags = product["tags"]?.AsArray().Select(x => x?.GetValue<string>()?.ToLowerInvariant()).ToHashSet() ?? [];
        foreach (var handle in new[] { "dairy", "beverages", "snacks", "frozen", "bakery", "supplements", "fresh-products", "grocery", "everyday-essentials" })
        {
            var tag = handle switch { "fresh-products" => "fresh products", "everyday-essentials" => "non food", _ => handle };
            if (tags.Contains(tag) && byHandle.TryGetValue(handle, out category)) break;
        }
    }
    if (category is null) continue;

    var brand = brands.FirstOrDefault(x => name.Equals(x.English, StringComparison.OrdinalIgnoreCase) ||
        name.StartsWith(x.English + " ", StringComparison.OrdinalIgnoreCase));
    rows.Add(new CatalogItem(sku, name, arabicName, category, brand));
}

var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options;
await using var db = new AppDbContext(options);
if (!await db.Database.CanConnectAsync()) throw new InvalidOperationException("CBKDev is unavailable.");
await using var transaction = await db.Database.BeginTransactionAsync();

var existingCategories = await db.Categories.ToDictionaryAsync(x => x.Code);
var existingBrands = await db.Brands.ToDictionaryAsync(x => x.Code);
var existingItemCodes = (await db.Items.Select(x => x.Code).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
var units = await db.Units.ToDictionaryAsync(x => x.Code);
foreach (var (code, name) in new[] { ("CTN", "Carton"), ("PKT", "Packet"), ("PCS", "Piece") })
{
    if (!units.ContainsKey(code)) db.Units.Add(units[code] = new Unit { Code = code, Name = name });
}

var addedCategories = 0;
foreach (var name in rows.Select(x => x.Category).DistinctBy(x => x.Handle))
{
    var code = CodeFor("HC", name.Handle);
    if (existingCategories.ContainsKey(code)) continue;
    db.Categories.Add(existingCategories[code] = new Category { Code = code, EnglishName = name.English, ArabicName = name.Arabic });
    addedCategories++;
}

var addedBrands = 0;
foreach (var name in rows.Where(x => x.Brand is not null).Select(x => x.Brand!).DistinctBy(x => x.Handle))
{
    var code = CodeFor("HB", name.Handle);
    if (existingBrands.ContainsKey(code)) continue;
    db.Brands.Add(existingBrands[code] = new Brand { Code = code, EnglishName = name.English, ArabicName = name.Arabic });
    addedBrands++;
}

await db.SaveChangesAsync();

var suppliers = new[]
{
    (English: "Kuwait Danish Dairy Company", Arabic: "شركة الألبان الكويتية الدانماركية"),
    (English: "Jassim Al Wazzan Sons General Trading Co. W.L.L.", Arabic: "شركة أولاد جاسم الوزان للتجارة العامة")
};
var supplierNames = (await db.Suppliers.Select(x => x.EnglishName).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);
var addedSuppliers = 0;
foreach (var (english, arabic) in suppliers)
{
    if (supplierNames.Contains(english)) continue;
    db.Suppliers.Add(new Supplier { EnglishName = english, ArabicName = arabic });
    addedSuppliers++;
}

var addedItems = 0;
foreach (var row in rows)
{
    if (!existingItemCodes.Add(row.Sku)) continue;
    db.Items.Add(new Item
    {
        Code = row.Sku,
        EnglishName = row.English,
        ArabicName = row.Arabic,
        CategoryId = existingCategories[CodeFor("HC", row.Category.Handle)].Id,
        BrandId = row.Brand is null ? null : existingBrands[CodeFor("HB", row.Brand.Handle)].Id,
        UnitId = units["PCS"].Id
    });
    addedItems++;
}

await db.SaveChangesAsync();
await transaction.CommitAsync();
Console.WriteLine($"CBKDev seeded: {addedItems} items, {addedCategories} categories, {addedBrands} brands, {addedSuppliers} suppliers. Source: {source}");

static bool HasArabic(string value) => value.Any(c => c is >= '\u0600' and <= '\u06FF');
static string CodeFor(string prefix, string value) => prefix + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))[..8];
record CatalogName(string Handle, string English, string Arabic);
record CatalogItem(string Sku, string English, string Arabic, CatalogName Category, CatalogName? Brand);
