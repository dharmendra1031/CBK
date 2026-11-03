using CBK.Data.Models;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace CBK.Web.Controllers;

public class AccountController(SignInManager<AppUser> signInManager, UserManager<AppUser> users) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login() => View(new LoginForm());

    [AllowAnonymous]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid)
            return View(form);

        var user = await users.FindByEmailAsync(form.Email.Trim());
        var result = user is null
            ? Microsoft.AspNetCore.Identity.SignInResult.Failed
            : await signInManager.PasswordSignInAsync(
                user, form.Password, form.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (!await users.IsInRoleAsync(user!, "Admin") &&
                !await users.IsInRoleAsync(user!, "LocationManager"))
            {
                await signInManager.SignOutAsync();
                ModelState.AddModelError(string.Empty, "Invalid email or password.");
                return View(form);
            }

            TempData["Success"] = "Signed in successfully.";
            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, "Invalid email or password.");
        return View(form);
    }

    [Authorize]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        TempData["Success"] = "Signed out.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    public IActionResult Denied() => View();
}
