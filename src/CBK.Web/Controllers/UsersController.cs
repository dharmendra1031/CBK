using System.Security.Claims;
using System.Globalization;
using CBK.Data.Data;
using CBK.Data.Models;
using CBK.Web.Services;
using CBK.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CBK.Web.Controllers;

[Authorize(Roles = "Admin")]
public class UsersController(AppDbContext db, UserManager<AppUser> users, LocationAccess access) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        const int pageSize = 25;
        var total = await db.Users.CountAsync();
        var pages = Math.Max(1, (total + pageSize - 1) / pageSize);
        page = Math.Clamp(page, 1, pages);

        var accounts = await db.Users.AsNoTracking()
            .OrderBy(x => x.Email)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
        var ids = accounts.Select(x => x.Id).ToArray();

        var roles = await (from userRole in db.UserRoles.AsNoTracking()
                           join role in db.Roles on userRole.RoleId equals role.Id
                           where ids.Contains(userRole.UserId)
                           select new { userRole.UserId, role.Name }).ToListAsync();

        var claims = await db.UserClaims.AsNoTracking()
            .Where(x => ids.Contains(x.UserId) && (x.ClaimType == LocationAccess.ClaimType || x.ClaimType == LocationAccess.DepartmentClaimType))
            .Select(x => new { x.UserId, x.ClaimType, x.ClaimValue })
            .ToListAsync();
        var locationIds = claims.Where(c => c.ClaimType == LocationAccess.ClaimType).Select(x => long.TryParse(x.ClaimValue, out var id) ? id : 0)
            .Where(x => x > 0).Distinct().ToArray();
        var locations = await db.Locations.AsNoTracking()
            .Where(x => locationIds.Contains(x.Id))
            .Select(x => new { x.Id, x.EnglishName }).ToDictionaryAsync(x => x.Id, x => x.EnglishName);

        var departmentIds = claims.Where(c => c.ClaimType == LocationAccess.DepartmentClaimType)
            .Select(c => long.TryParse(c.ClaimValue, out var id) ? id : 0)
            .Where(id => id > 0).Distinct().ToArray();
        var departments = await db.BranchDepartments.AsNoTracking()
            .Where(x => departmentIds.Contains(x.Id))
            .Select(x => new { x.Id, Name = x.Location.EnglishName + " / " + x.Department.EnglishName })
            .ToDictionaryAsync(x => x.Id, x => x.Name);

        var rows = accounts.Select(x => new UserRow
        {
            Id = x.Id,
            Email = x.Email ?? string.Empty,
            Role = roles.FirstOrDefault(r => r.UserId == x.Id)?.Name ?? "Unassigned",
            Status = x.LockoutEnd is null || x.LockoutEnd <= DateTimeOffset.UtcNow
                ? "Active" : x.LockoutEnd == DateTimeOffset.MaxValue ? "Disabled" : "Locked",
            Locations = string.Join(", ", claims.Where(c => c.UserId == x.Id && long.TryParse(c.ClaimValue, out _))
                .Select(c => (c.ClaimType == LocationAccess.DepartmentClaimType ? departments : locations)
                    .GetValueOrDefault(long.Parse(c.ClaimValue!)))
                .Where(name => name is not null))
        }).ToList();

        return View(new PagedList<UserRow> { Items = rows, Page = page, TotalPages = pages, TotalCount = total });
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var form = new UserForm();
        await LoadLocations(form);
        return View("Form", form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserForm form)
    {
        await ValidateForm(form, isNew: true);
        if (!ModelState.IsValid)
        {
            await LoadLocations(form);
            return View("Form", form);
        }

        var email = form.Email.Trim();
        var user = new AppUser
        {
            Email = email, UserName = email, EmailConfirmed = true, LockoutEnabled = true
        };
        var result = await users.CreateAsync(user, form.Password!);
        if (!result.Succeeded)
        {
            AddErrors(result);
            await LoadLocations(form);
            return View("Form", form);
        }

        result = await users.AddToRoleAsync(user, form.Role);
        if (result.Succeeded)
            result = await users.AddClaimsAsync(user, AssignmentClaims(form));
        if (result.Succeeded && !form.IsActive)
            result = await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);

        if (!result.Succeeded)
        {
            await users.DeleteAsync(user);
            AddErrors(result);
            await LoadLocations(form);
            return View("Form", form);
        }

        TempData["Success"] = "User created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();

        var roles = await users.GetRolesAsync(user);
        var form = new UserForm
        {
            Id = id,
            Email = user.Email ?? string.Empty,
            Role = roles.Contains("Admin") ? "Admin" : roles.Contains("DepartmentUser") ? "DepartmentUser" : "LocationManager",
            IsActive = user.LockoutEnd != DateTimeOffset.MaxValue,
            LocationIds = (await access.AssignedIdsAsync(id)).ToList(),
            BranchDepartmentIds = (await users.GetClaimsAsync(user)).Where(c => c.Type == LocationAccess.DepartmentClaimType)
                .Select(c => long.TryParse(c.Value, out var mappingId) ? mappingId : 0).Where(mappingId => mappingId > 0).Distinct().ToList()
        };
        await LoadLocations(form);
        return View("Form", form);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, UserForm form)
    {
        if (id != form.Id) return BadRequest();
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();

        form.Email = user.Email ?? string.Empty;
        await ValidateForm(form, isNew: false);

        var isSelf = User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString();
        var currentRoles = await users.GetRolesAsync(user);
        if (isSelf && (form.Role != "Admin" || !form.IsActive))
            ModelState.AddModelError(string.Empty, "You cannot remove your own Admin access.");

        if (currentRoles.Contains("Admin") && (form.Role != "Admin" || !form.IsActive))
        {
            var admins = await users.GetUsersInRoleAsync("Admin");
            if (admins.Count(x => x.LockoutEnd is null || x.LockoutEnd <= DateTimeOffset.UtcNow) <= 1)
                ModelState.AddModelError(string.Empty, "Keep at least one active Admin.");
        }

        if (!ModelState.IsValid)
        {
            await LoadLocations(form);
            return View("Form", form);
        }

        await using var tx = await db.Database.BeginTransactionAsync();
        var toRemove = currentRoles.Where(x => x != form.Role).ToArray();
        var result = await users.RemoveFromRolesAsync(user, toRemove);
        if (result.Succeeded && !currentRoles.Contains(form.Role))
            result = await users.AddToRoleAsync(user, form.Role);

        if (result.Succeeded)
        {
            var existingClaims = (await users.GetClaimsAsync(user))
                .Where(x => x.Type == LocationAccess.ClaimType || x.Type == LocationAccess.DepartmentClaimType).ToList();
            result = await users.RemoveClaimsAsync(user, existingClaims);
            if (result.Succeeded)
                result = await users.AddClaimsAsync(user, AssignmentClaims(form));
        }

        if (result.Succeeded)
            result = await users.SetLockoutEndDateAsync(user, form.IsActive ? null : DateTimeOffset.MaxValue);
        if (result.Succeeded)
            result = await users.UpdateSecurityStampAsync(user);

        if (!result.Succeeded)
        {
            AddErrors(result);
            await LoadLocations(form);
            return View("Form", form);
        }

        await tx.CommitAsync();
        TempData["Success"] = "User access updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(long id)
    {
        var user = await users.FindByIdAsync(id.ToString());
        return user is null ? NotFound() : View(new PasswordResetForm
        {
            UserId = id, Email = user.Email ?? string.Empty
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(long id, PasswordResetForm form)
    {
        if (id != form.UserId) return BadRequest();
        var user = await users.FindByIdAsync(id.ToString());
        if (user is null) return NotFound();

        form.Email = user.Email ?? string.Empty;
        if (!ModelState.IsValid) return View(form);

        var token = await users.GeneratePasswordResetTokenAsync(user);
        var result = await users.ResetPasswordAsync(user, token, form.Password);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(form);
        }

        TempData["Success"] = "Password updated. Existing sessions will be invalidated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateForm(UserForm form, bool isNew)
    {
        if (form.Role is not ("Admin" or "LocationManager" or "DepartmentUser"))
            ModelState.AddModelError(nameof(form.Role), "Select a valid role.");

        if (isNew && string.IsNullOrWhiteSpace(form.Password))
            ModelState.AddModelError(nameof(form.Password), "Enter an initial password.");

        if (form.Role == "LocationManager")
        {
            form.LocationIds = form.LocationIds.Distinct().ToList();
            if (form.IsActive && form.LocationIds.Count == 0)
                ModelState.AddModelError(nameof(form.LocationIds), "Assign at least one location.");

            var valid = await db.Locations.CountAsync(x => x.IsActive && form.LocationIds.Contains(x.Id));
            if (valid != form.LocationIds.Count)
                ModelState.AddModelError(nameof(form.LocationIds), "Select only active locations.");
        }
        else
        {
            form.LocationIds.Clear();
        }

        if (form.Role == "DepartmentUser")
        {
            form.BranchDepartmentIds = form.BranchDepartmentIds.Distinct().ToList();
            if (form.BranchDepartmentIds.Count == 0)
                ModelState.AddModelError(nameof(form.BranchDepartmentIds), "Assign at least one branch department.");
            var valid = await db.BranchDepartments.CountAsync(x => x.IsActive && x.Location.IsActive &&
                x.Department.IsActive && form.BranchDepartmentIds.Contains(x.Id));
            if (valid != form.BranchDepartmentIds.Count)
                ModelState.AddModelError(nameof(form.BranchDepartmentIds), "Select only active branch departments.");
            // Until all department workflows are scoped, provisioning is allowed but login is not.
            if (form.IsActive)
                ModelState.AddModelError(nameof(form.IsActive), "Department users must remain inactive until department stock access is enabled.");
        }
        else
        {
            form.BranchDepartmentIds.Clear();
        }
    }

    private static List<Claim> AssignmentClaims(UserForm form) => form.Role switch
    {
        "LocationManager" => form.LocationIds.Select(id => new Claim(LocationAccess.ClaimType,
            id.ToString(CultureInfo.InvariantCulture))).ToList(),
        "DepartmentUser" => form.BranchDepartmentIds.Select(id => new Claim(LocationAccess.DepartmentClaimType,
            id.ToString(CultureInfo.InvariantCulture))).ToList(),
        _ => []
    };

    private async Task LoadLocations(UserForm form)
    {
        form.Locations = await db.Locations.AsNoTracking()
            .Where(x => x.IsActive || form.LocationIds.Contains(x.Id))
            .OrderBy(x => x.EnglishName)
            .Select(x => new SelectListItem(x.EnglishName, x.Id.ToString()))
            .ToListAsync();

        var arabic = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        var mappings = await db.BranchDepartments.AsNoTracking()
            .Where(x => (x.IsActive && x.Location.IsActive && x.Department.IsActive) ||
                form.BranchDepartmentIds.Contains(x.Id))
            .OrderBy(x => x.Location.EnglishName).ThenBy(x => x.Department.EnglishName)
            .Select(x => new { x.Id, Branch = arabic ? x.Location.ArabicName : x.Location.EnglishName,
                Department = arabic ? x.Department.ArabicName : x.Department.EnglishName })
            .ToListAsync();
        form.BranchDepartments = mappings.Select(x => new SelectListItem(
            x.Branch + " / " + x.Department, x.Id.ToString(CultureInfo.InvariantCulture))).ToList();
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
}
