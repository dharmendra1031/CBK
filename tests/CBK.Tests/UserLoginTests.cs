using CBK.Data.Data;
using CBK.Data.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CBK.Tests;

public sealed class UserLoginTests
{
    [Theory]
    [InlineData("manager@example.com", "manager@example.com")]
    [InlineData("old-username", "manager@example.com")]
    public async Task CreatedUserCanSignInWithEmail(string userName, string email)
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connection));
        services.AddHttpContextAccessor();
        services.AddIdentity<AppUser, AppRole>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 10;
        })
        .AddEntityFrameworkStores<AppDbContext>()
        .AddDefaultTokenProviders();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await context.Database.EnsureCreatedAsync();

        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<AppRole>>();
        var signIn = scope.ServiceProvider.GetRequiredService<SignInManager<AppUser>>();

        Assert.True((await roles.CreateAsync(new AppRole { Name = "LocationManager" })).Succeeded);
        var user = new AppUser
        {
            UserName = userName,
            Email = email,
            EmailConfirmed = true,
            LockoutEnabled = true
        };
        const string password = "SecurePassword123!";
        Assert.True((await users.CreateAsync(user, password)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, "LocationManager")).Succeeded);

        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        accessor.HttpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };

        var account = await users.FindByEmailAsync(email);
        Assert.NotNull(account);
        var result = await signIn.PasswordSignInAsync(account!, password, false, lockoutOnFailure: true);

        Assert.True(result.Succeeded);
        Assert.True(await users.IsInRoleAsync(account!, "LocationManager"));
    }
}
