using System.Text;
using Microsoft.AspNetCore.Identity;

Console.Write("Choose Admin password (at least 10 characters): ");
var password = ReadPassword();
if (password.Length < 10)
{
    Console.Error.WriteLine("Password must contain at least 10 characters.");
    return 1;
}

var hasher = new PasswordHasher<IdentityUser<long>>();
var hash = hasher.HashPassword(new IdentityUser<long>(), password);
Console.WriteLine("\nCopy this hash into CreateAdmin.sql as @PasswordHash:");
Console.WriteLine(hash);
return 0;

static string ReadPassword()
{
    var password = new StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(intercept: true);
        if (key.Key == ConsoleKey.Enter)
        {
            Console.WriteLine();
            return password.ToString();
        }
        if (key.Key == ConsoleKey.Backspace)
        {
            if (password.Length > 0) password.Length--;
            continue;
        }
        if (!char.IsControl(key.KeyChar))
            password.Append(key.KeyChar);
    }
}
