// Member 1
using CampusEvents.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Pages.Dev;

// Development only: confirms that the migration and the sample data are in place.
public class DatabaseModel(ApplicationDbContext db, IWebHostEnvironment environment) : PageModel
{
    public string Server { get; private set; } = "";
    public string Database { get; private set; } = "";
    public List<string> Migrations { get; private set; } = [];
    public List<(string Table, int Rows)> Tables { get; } = [];

    public async Task<IActionResult> OnGetAsync()
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        var connection = db.Database.GetDbConnection();
        Server = connection.DataSource;
        Database = connection.Database;
        Migrations = (await db.Database.GetAppliedMigrationsAsync()).ToList();

        Tables.Add(("Users", await db.Users.CountAsync()));
        Tables.Add(("Roles", await db.Roles.CountAsync()));
        Tables.Add(("Categories", await db.Categories.CountAsync()));
        Tables.Add(("Events", await db.Events.CountAsync()));
        Tables.Add(("Registrations", await db.EventRegistrations.CountAsync()));
        Tables.Add(("Attendance records", await db.Attendances.CountAsync()));

        return Page();
    }
}
