// Member 1
using CampusEvents.Data;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// Member 1 and Member 2
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;

        // Five wrong passwords lock the account for five minutes.
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);

        // Part of the database design: changing it needs a new migration.
        options.Stores.MaxLengthForKeys = 128;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddClaimsPrincipalFactory<ApplicationUserClaimsFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";

    // Answer "403 Forbidden" at the address the user asked for, instead of
    // redirecting. Pages/Status.cshtml then shows the message.
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

// A changed role, a locked account or a new password reaches open sessions within a minute.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

// Member 1 and Member 2
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.StudentOnly, policy => policy.RequireRole(Roles.Student))
    .AddPolicy(Policies.ManageEvents, policy => policy.RequireRole(Roles.Organizer, Roles.Administrator))
    .AddPolicy(Policies.AdministratorOnly, policy => policy.RequireRole(Roles.Administrator));

// Member 1
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<CampusClock>();
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<EventManagementService>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<AttendanceService>();
builder.Services.AddScoped<UserAdminService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<ReportService>();

// Member 1 and Member 2
// Every page in these folders is protected, including pages added later.
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Student", Policies.StudentOnly);
    options.Conventions.AuthorizeFolder("/Organizer", Policies.ManageEvents);
    options.Conventions.AuthorizeFolder("/Admin", Policies.AdministratorOnly);
    options.Conventions.AuthorizePage("/Account/Profile");
    options.Conventions.AuthorizePage("/Account/ChangePassword");
});

// Member 1
var app = builder.Build();

await DatabaseSeeder.InitializeAsync(app);

// In Development the framework shows a detailed error page. Everywhere else,
// users get a friendly page with no stack trace.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Member 1
// Shows Pages/Status.cshtml for 404 and other empty error responses.
app.UseStatusCodePagesWithReExecute("/Status/{0}");

app.UseHttpsRedirection();

// Dates and numbers look the same whatever language the server's Windows uses.
app.UseRequestLocalization("en-US");

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
