using EmergencySupport.Core;
using EmergencySupport.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmergencySupport.Data.Seed;

public sealed record SeedOptions(
    bool Migrate,
    bool Demo,
    string DemoPassword,
    string? AdminEmail,
    string? AdminPassword);

public static class DbInitializer
{
    public static async Task InitializeAsync(
        AppDbContext db, UserManager<AppUser> users, RoleManager<AppRole> roles, SeedOptions options)
    {
        if (options.Migrate)
        {
            if (db.Database.IsRelational() && !db.Database.IsSqlite()) await db.Database.MigrateAsync();
            else await db.Database.EnsureCreatedAsync();
        }

        foreach (var role in Roles.All)
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new AppRole(role));

        if (!string.IsNullOrWhiteSpace(options.AdminEmail) && !string.IsNullOrWhiteSpace(options.AdminPassword)
            && await users.FindByEmailAsync(options.AdminEmail) is null)
        {
            await CreateUserAsync(users, options.AdminEmail, "Administrator", Roles.Admin, options.AdminPassword);
        }

        if (options.Demo)
        {
            await DemoData.EnsureUsersAsync(db, users, options.DemoPassword);
            if (!await db.Incidents.AnyAsync())
                await DemoData.SeedIncidentsAsync(db, users);
        }
    }

    public static async Task<AppUser> CreateUserAsync(
        UserManager<AppUser> users, string email, string fullName, string role, string password, string? phone = null, string? address = null)
    {
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            PhoneNumber = phone,
            Address = address,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };
        var created = await users.CreateAsync(user, password);
        if (!created.Succeeded)
            throw new InvalidOperationException("Could not create user " + email + ": " +
                string.Join("; ", created.Errors.Select(e => e.Description)));
        await users.AddToRoleAsync(user, role);
        return user;
    }
}
