// Member 1
using System.Security.Claims;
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
    // Test classes in this collection share one database and run one after another.
    public const string Collection = "Database";

    private ServiceProvider services = null!;
    private int userNumber;
    private string organizerId = "";

    // The category of every event these tests create.
    public int CategoryId { get; private set; }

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
        collection.AddLogging();
        // The same key length as in Program.cs, so the model matches the migration.
        collection.AddIdentityCore<ApplicationUser>(options => options.Stores.MaxLengthForKeys = 128)
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();
        collection.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connection.ConnectionString));
        collection.AddSingleton(TimeProvider.System);
        collection.AddSingleton<CampusClock>();
        collection.AddScoped<RegistrationService>();
        collection.AddScoped<AttendanceService>();
        collection.AddScoped<UserAdminService>();
        collection.AddScoped<CategoryService>();
        collection.AddScoped<ReportService>();
        services = collection.BuildServiceProvider();

        await UseDatabaseAsync(async db =>
        {
            await db.Database.EnsureDeletedAsync();
            await db.Database.MigrateAsync();

            var category = new Category { Name = "Test" };
            db.Categories.Add(category);
            await db.SaveChangesAsync();
            CategoryId = category.Id;
        });
        organizerId = (await AddStudentsAsync(1))[0];

        await UseAsync<RoleManager<IdentityRole>>(async roles =>
        {
            foreach (var role in Roles.All)
            {
                await roles.CreateAsync(new IdentityRole(role));
            }
        });
    }

    public async Task DisposeAsync()
    {
        await UseDatabaseAsync(db => db.Database.EnsureDeletedAsync());
        await services.DisposeAsync();
    }

    // Member 1
    public DateTime Now => services.GetRequiredService<CampusClock>().Now;

    // Each call gets its own database connection, like a separate visitor.
    public Task UseDatabaseAsync(Func<ApplicationDbContext, Task> work) => UseAsync(work);

    public async Task UseAsync<T>(Func<T, Task> work) where T : notnull
    {
        await using var scope = services.CreateAsyncScope();
        await work(scope.ServiceProvider.GetRequiredService<T>());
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

    public async Task<AttendanceResult> SaveAttendanceAsync(
        int eventId, ClaimsPrincipal user, params (int RegistrationId, AttendanceStatus Status)[] marks)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AttendanceService>()
            .SaveAsync(eventId, marks.ToDictionary(m => m.RegistrationId, m => m.Status), user);
    }

    // The organizer of every event these tests create.
    public ClaimsPrincipal Organizer => SignedIn(organizerId, Roles.Organizer);

    public static ClaimsPrincipal SignedIn(string userId, string role) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, userId), new Claim(ClaimTypes.Role, role)], "Test"));

    // Member 1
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
        int capacity, EventStatus status = EventStatus.Published, int deadlineInHours = 24,
        int startInHours = 72)
    {
        var item = new Event
        {
            Title = "Test event",
            Description = "Test",
            Venue = "Test",
            CategoryId = CategoryId,
            OrganizerId = organizerId,
            StartDate = Now.AddHours(startInHours),
            EndDate = Now.AddHours(startInHours + 2),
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

    // Adds a registration directly, for events that no longer accept them.
    public async Task<int> AddRegistrationAsync(
        int eventId, RegistrationStatus status = RegistrationStatus.Confirmed)
    {
        var registration = new EventRegistration
        {
            EventId = eventId,
            StudentId = (await AddStudentsAsync(1))[0],
            RegistrationDate = Now.AddDays(-7),
            Status = status
        };
        await UseDatabaseAsync(async db =>
        {
            db.EventRegistrations.Add(registration);
            await db.SaveChangesAsync();
            if (status == RegistrationStatus.Confirmed)
            {
                await db.Events.Where(e => e.Id == eventId).ExecuteUpdateAsync(set =>
                    set.SetProperty(e => e.ConfirmedCount, e => e.ConfirmedCount + 1));
            }
        });
        return registration.Id;
    }

    // Member 1
    public async Task<List<AttendanceStatus>> GetAttendanceAsync(int registrationId)
    {
        List<AttendanceStatus> result = [];
        await UseDatabaseAsync(async db => result = await db.Attendances
            .Where(a => a.EventRegistrationId == registrationId)
            .Select(a => a.AttendanceStatus)
            .ToListAsync());
        return result;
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

[CollectionDefinition(DatabaseFixture.Collection)]
public class DatabaseCollection : ICollectionFixture<DatabaseFixture>;
