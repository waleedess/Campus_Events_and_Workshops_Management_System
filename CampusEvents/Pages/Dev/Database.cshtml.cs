using CampusEvents.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Pages.Dev;

// Development only: confirms that the app can reach SQL Server.
public class DatabaseModel(ApplicationDbContext db, IWebHostEnvironment environment) : PageModel
{
    public string Server { get; private set; } = "";
    public string Database { get; private set; } = "";
    public string ServerVersion { get; private set; } = "";
    public bool DatabaseExists { get; private set; }
    public string? Error { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        var settings = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
        Server = settings.DataSource;
        Database = settings.InitialCatalog;

        // The CampusEvents database does not exist until phase 2, so connect to
        // the built-in master database and look for it from there.
        settings.InitialCatalog = "master";

        try
        {
            await using var connection = new SqlConnection(settings.ConnectionString);
            await connection.OpenAsync();
            ServerVersion = connection.ServerVersion;

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT DB_ID(@name)";
            command.Parameters.AddWithValue("@name", Database);
            DatabaseExists = await command.ExecuteScalarAsync() is not (null or DBNull);
        }
        catch (Exception ex) when (ex is SqlException or PlatformNotSupportedException)
        {
            Error = ex.Message;
        }

        return Page();
    }
}
