using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CBK.Web.ViewModels;

public sealed class UserForm
{
    public long Id { get; set; }

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "LocationManager";

    [StringLength(100, MinimumLength = 10)]
    public string? Password { get; set; }

    public bool IsActive { get; set; } = true;
    public List<long> LocationIds { get; set; } = [];

    [ValidateNever]
    public List<SelectListItem> Locations { get; set; } = [];

    public List<long> BranchDepartmentIds { get; set; } = [];

    [ValidateNever]
    public List<SelectListItem> BranchDepartments { get; set; } = [];
}

public sealed class UserRow
{
    public long Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Status { get; set; } = "Active";
    public string Locations { get; set; } = string.Empty;
}

public sealed class PasswordResetForm
{
    public long UserId { get; set; }

    [ValidateNever]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 10)]
    public string Password { get; set; } = string.Empty;

    [Required, Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;
}
