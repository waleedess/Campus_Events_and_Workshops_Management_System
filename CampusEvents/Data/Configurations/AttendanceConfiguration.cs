// Member 1
using CampusEvents.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusEvents.Data.Configurations;

public class AttendanceConfiguration : IEntityTypeConfiguration<Attendance>
{
    public void Configure(EntityTypeBuilder<Attendance> builder)
    {
        builder.Property(a => a.AttendanceStatus).HasConversion<string>().HasMaxLength(20);

        // One-to-one: EF Core also creates a unique index on EventRegistrationId.
        builder.HasOne(a => a.EventRegistration)
            .WithOne(r => r.Attendance)
            .HasForeignKey<Attendance>(a => a.EventRegistrationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.RecordedBy)
            .WithMany()
            .HasForeignKey(a => a.RecordedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
