using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,User")]
public class PurchaseOrdersController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult Create() => View();
}
