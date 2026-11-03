using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin")]
public class ApprovalsController : Controller
{
    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public IActionResult Review() => View();
}
