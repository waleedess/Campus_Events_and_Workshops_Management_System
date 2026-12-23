// Member 1
namespace CampusEvents.Models;

public class EventRegistration
{
    public int Id { get; set; }
    public DateTime RegistrationDate { get; set; }
    public RegistrationStatus Status { get; set; } = RegistrationStatus.Confirmed;

    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public string StudentId { get; set; } = "";
    public ApplicationUser Student { get; set; } = null!;

    // Null until the organizer records attendance.
    public Attendance? Attendance { get; set; }
}

public enum RegistrationStatus
{
    Confirmed,
    Cancelled
}
