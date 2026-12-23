using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Data;

// Phase 2 adds the Identity tables and the Event, Category, EventRegistration
// and Attendance sets here, followed by the first migration.
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options)
{
}
