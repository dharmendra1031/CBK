using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,User")]
public class StockController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();
}
