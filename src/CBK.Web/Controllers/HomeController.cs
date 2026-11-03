using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin,LocationManager")]
public class HomeController : Controller
{
    public IActionResult Index() => View();

    [AllowAnonymous]
    public IActionResult Error()
    {
        TempData["Error"] = "Something went wrong. Please try again or contact the administrator.";
        return View();
    }
}
