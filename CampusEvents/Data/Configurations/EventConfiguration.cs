// Member 1
using CampusEvents.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusEvents.Data.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.Property(e => e.Title).HasMaxLength(120);
        builder.Property(e => e.Description).HasMaxLength(4000);
        builder.Property(e => e.Requirements).HasMaxLength(1000);
        builder.Property(e => e.Venue).HasMaxLength(150);

        // Stored as text so the table is readable in SSMS.
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);

        // Member 1
        // The last line of defence: SQL Server refuses rows that break these.
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Events_EndDate", "[EndDate] > [StartDate]");
            table.HasCheckConstraint("CK_Events_RegistrationDeadline", "[RegistrationDeadline] <= [StartDate]");
            table.HasCheckConstraint("CK_Events_Capacity", "[Capacity] > 0");
            table.HasCheckConstraint("CK_Events_ConfirmedCount", "[ConfirmedCount] BETWEEN 0 AND [Capacity]");
        });

        // The catalogue filters by status and sorts by start date.
        builder.HasIndex(e => new { e.Status, e.StartDate });

        // Member 1
        builder.HasOne(e => e.Category)
            .WithMany(c => c.Events)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Organizer)
            .WithMany()
            .HasForeignKey(e => e.OrganizerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
