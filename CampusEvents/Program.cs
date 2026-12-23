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

// User and role storage. Phase 3 adds sign-in and the account pages.
builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;

        // The account pages in phase 3 use this key length. Setting it now
        // avoids an extra migration later.
        options.Stores.MaxLengthForKeys = 128;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<CampusClock>();

builder.Services.AddRazorPages();

var app = builder.Build();

await DatabaseSeeder.InitializeAsync(app);

// In Development the framework shows a detailed error page. Everywhere else,
// users get a friendly page with no stack trace.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Shows Pages/Status.cshtml for 404 and other empty error responses.
app.UseStatusCodePagesWithReExecute("/Status/{0}");

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
