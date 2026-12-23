using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CampusEvents.Tests;

// Creates an empty database called CampusEvents_Tests on the website's SQL Server,
// using the real migrations, and deletes it when the tests finish. The website's
// own database is never touched.
public class DatabaseFixture : IAsyncLifetime
{
    private ServiceProvider services = null!;
    private int categoryId;
    private string organizerId = "";
    private int userNumber;

    public async Task InitializeAsync()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("website-settings.json")
            .AddUserSecrets<ApplicationDbContext>(optional: true)
            .Build();

        var connection = new SqlConnectionStringBuilder(configuration.GetConnectionString("DefaultConnection"))
        {
            InitialCatalog = "CampusEvents_Tests"
        };

        var collection = new ServiceCollection();
        // The same key length as in Program.cs, so the model matches the migration.
        collection.Configure<IdentityOptions>(options => options.Stores.MaxLengthForKeys = 128);
        collection.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connection.ConnectionString));
        collection.AddSingleton(TimeProvider.System);
        collection.AddSingleton<CampusClock>();
        collection.AddScoped<RegistrationService>();
        services = collection.BuildServiceProvider();

        await UseDatabaseAsync(async db =>
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();

            var category = new Category { Name = "Test" };
            db.Categories.Add(category);
            await db.SaveChangesAsync();
            categoryId = category.Id;
        });
        organizerId = (await AddStudentsAsync(1))[0];
    }

    public async Task DisposeAsync()
    {
        await UseDatabaseAsync(db => db.Database.EnsureDeletedAsync());
        await services.DisposeAsync();
    }

    public DateTime Now => services.GetRequiredService<CampusClock>().Now;

    // Each call gets its own database connection, like a separate visitor.
    public async Task UseDatabaseAsync(Func<ApplicationDbContext, Task> work)
    {
        await using var scope = services.CreateAsyncScope();
        await work(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    public async Task<RegisterResult> RegisterAsync(int eventId, string studentId)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<RegistrationService>().RegisterAsync(eventId, studentId);
    }

    public async Task<bool> CancelAsync(int eventId, string studentId)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<RegistrationService>().CancelAsync(eventId, studentId);
    }

    public async Task<List<string>> AddStudentsAsync(int count)
    {
        var students = Enumerable.Range(0, count).Select(_ =>
        {
            var name = $"user{Interlocked.Increment(ref userNumber)}@test.example";
            return new ApplicationUser
            {
                UserName = name,
                NormalizedUserName = name.ToUpperInvariant(),
                Email = name,
                NormalizedEmail = name.ToUpperInvariant(),
                FullName = "Test User"
            };
        }).ToList();

        await UseDatabaseAsync(async db =>
        {
            db.Users.AddRange(students);
            await db.SaveChangesAsync();
        });
        return students.Select(s => s.Id).ToList();
    }

    public async Task<int> AddEventAsync(
        int capacity, EventStatus status = EventStatus.Published, int deadlineInHours = 24)
    {
        var item = new Event
        {
            Title = "Test event",
            Description = "Test",
            Venue = "Test",
            CategoryId = categoryId,
            OrganizerId = organizerId,
            StartDate = Now.AddDays(3),
            EndDate = Now.AddDays(3).AddHours(2),
            RegistrationDeadline = Now.AddHours(deadlineInHours),
            Capacity = capacity,
            Status = status
        };
        await UseDatabaseAsync(async db =>
        {
            db.Events.Add(item);
            await db.SaveChangesAsync();
        });
        return item.Id;
    }

    // The stored seat count, the number of confirmed rows, and the number of all rows.
    public async Task<(int Counter, int Confirmed, int Rows)> CountAsync(int eventId)
    {
        var result = (0, 0, 0);
        await UseDatabaseAsync(async db =>
        {
            var counter = await db.Events.Where(e => e.Id == eventId).Select(e => e.ConfirmedCount).SingleAsync();
            var rows = db.EventRegistrations.Where(r => r.EventId == eventId);
            result = (counter,
                await rows.CountAsync(r => r.Status == RegistrationStatus.Confirmed),
                await rows.CountAsync());
        });
        return result;
    }
}
