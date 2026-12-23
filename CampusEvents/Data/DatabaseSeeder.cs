// Member 1
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Data;

// Runs at startup. It is safe to run again: anything that already exists is kept.
public static class DatabaseSeeder
{
    private const string AdminEmail = "admin@campus.example";

    public static async Task InitializeAsync(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<ApplicationDbContext>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var password = app.Configuration["Seed:Password"];

        if (app.Environment.IsDevelopment())
        {
            if (!db.Database.GetMigrations().Any())
            {
                throw new InvalidOperationException(
                    "The project has no migration yet. In the Package Manager Console, run: " +
                    "Add-Migration InitialCreate -OutputDir Data/Migrations");
            }

            // Creates the database if needed and applies new migrations.
            await db.Database.MigrateAsync();
        }

        foreach (var role in Roles.All)
        {
            if (!await roles.RoleExistsAsync(role))
            {
                Check(await roles.CreateAsync(new IdentityRole(role)));
            }
        }

        await EnsureUserAsync(users, AdminEmail, "Site Administrator", Roles.Administrator, password);

        if (app.Environment.IsDevelopment())
        {
            await AddSampleDataAsync(db, users, services.GetRequiredService<CampusClock>(), password);
        }
    }

    // Member 1
    private static async Task AddSampleDataAsync(
        ApplicationDbContext db, UserManager<ApplicationUser> users, CampusClock clock, string? password)
    {
        if (await db.Events.AnyAsync())
        {
            return;
        }

        var organizers = new List<ApplicationUser>();
        foreach (var (email, name) in SampleData.Organizers)
        {
            organizers.Add(await EnsureUserAsync(users, email, name, Roles.Organizer, password));
        }

        var students = new List<ApplicationUser>();
        foreach (var (email, name) in SampleData.Students)
        {
            students.Add(await EnsureUserAsync(users, email, name, Roles.Student, password));
        }

        // SaveChanges writes everything in one transaction, so a failure
        // leaves no half-filled tables behind.
        db.Events.AddRange(SampleData.CreateEvents(organizers, students, clock.Now));
        await db.SaveChangesAsync();
    }

    // Member 1
    private static async Task<ApplicationUser> EnsureUserAsync(
        UserManager<ApplicationUser> users, string email, string fullName, string role, string? password)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            if (string.IsNullOrEmpty(password))
            {
                throw new InvalidOperationException(
                    "Set the password for the seeded accounts first. In the folder that contains " +
                    "CampusEvents.slnx, run: " +
                    "dotnet user-secrets set 'Seed:Password' '<your password>' --project CampusEvents");
            }

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName
            };
            Check(await users.CreateAsync(user, password));
        }

        // Keeps a role that an administrator changed later.
        if ((await users.GetRolesAsync(user)).Count == 0)
        {
            Check(await users.AddToRoleAsync(user, role));
        }

        return user;
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Seeding failed: " + string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
