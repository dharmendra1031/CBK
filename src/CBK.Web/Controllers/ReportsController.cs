using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,LocationManager")]
public class ReportsController : Controller
{
    private static readonly IReadOnlyDictionary<string, string> ReportNames =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["stock"] = "Stock Report",
            ["opening"] = "Opening Stock Report",
            ["purchase"] = "Purchase Order Report",
            ["receiving"] = "Receiving Report",
            ["transfer"] = "Transfer Report",
            ["location"] = "Location-wise Stock",
            ["supplier"] = "Supplier-wise Purchase"
        };

    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult Detail(string type)
    {
        if (string.IsNullOrWhiteSpace(type) || !ReportNames.TryGetValue(type, out var name))
            return NotFound();

        ViewData["Title"] = name;
        ViewData["ReportType"] = type.ToLowerInvariant();
        return View();
    }
}
