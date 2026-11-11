using DigitalTwinWarehouse.Api.Domain.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DigitalTwinWarehouse.Api.Infrastructure.Persistence.Seeding;

public static class WarehouseAccountSeeder
{
    public static async Task CreateAsync(WarehouseDbContext db)
    {
        if (Console.IsInputRedirected)
        {
            throw new InvalidOperationException("Run account setup in an interactive terminal.");
        }

        var hasher = new PasswordHasher<WarehouseUser>();
        foreach (var (id, role) in new[]
        {
            ("EMPLOYEE-001", WarehouseRoles.Employee),
            ("ADMIN-001", WarehouseRoles.Admin)
        })
        {
            if (await db.Users.AnyAsync(user => user.UserId == id))
            {
                Console.WriteLine($"{id} already exists.");
                continue;
            }

            var account = new WarehouseUser { UserId = id };
            account.PasswordHash = hasher.HashPassword(account, ReadPassword(id));
            account.Roles.Add(new WarehouseUserRole { UserId = id, Role = role });
            db.Users.Add(account);
        }

        await db.SaveChangesAsync();
    }

    private static string ReadPassword(string userId)
    {
        while (true)
        {
            Console.Write($"Password for {userId} (6–256 characters): ");
            var password = ReadHidden();
            Console.Write("Confirm password: ");
            if (password.Length is >= 6 and <= 256 && password == ReadHidden())
            {
                return password;
            }

            // Always consume the confirmation, including for invalid lengths.
            if (password.Length is < 6 or > 256) ReadHidden();
            Console.WriteLine("Passwords must match and contain 6–256 characters.");
        }
    }

    private static string ReadHidden()
    {
        var input = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return input.ToString();
            }

            if (key.Key == ConsoleKey.Backspace && input.Length > 0) input.Length--;
            else if (!char.IsControl(key.KeyChar)) input.Append(key.KeyChar);
        }
    }
}
