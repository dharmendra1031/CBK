using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace CBK.Web.Controllers;

public class LanguageController : Controller
{
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Change(string culture, string returnUrl = "/")
    {
        if (culture is not ("en" or "ar"))
            return BadRequest();

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                HttpOnly = true,
                IsEssential = true,
                Secure = Request.IsHttps,
                SameSite = SameSiteMode.Lax
            });

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }
}
