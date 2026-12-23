// Member 1
namespace CampusEvents.Models;

public class Event
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string? Requirements { get; set; }
    public string Venue { get; set; } = "";

    // All dates are campus local time. See Services/CampusClock.cs.
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public DateTime RegistrationDeadline { get; set; }

    public int Capacity { get; set; }

    // Seats taken. Change it only together with a registration, in one
    // transaction, so it always matches the confirmed registrations.
    public int ConfirmedCount { get; set; }

    public EventStatus Status { get; set; } = EventStatus.Draft;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public string OrganizerId { get; set; } = "";
    public ApplicationUser Organizer { get; set; } = null!;

    public List<EventRegistration> Registrations { get; set; } = [];

    // Calculated, not stored.
    public int AvailableSeats => Capacity - ConfirmedCount;
}

public enum EventStatus
{
    Draft,
    Published,
    Cancelled
}
