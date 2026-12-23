using CampusEvents.Models;

namespace CampusEvents.Services;

// What the visitor typed or picked in the catalogue's filter form.
public record EventFilter(
    string? Title, int? CategoryId, DateOnly? From, DateOnly? To, bool OpenOnly, int Page);

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int TotalPages);

// What a card in a list shows.
public class EventCard
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public string Category { get; init; } = "";
    public string Venue { get; init; } = "";
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
    public DateTime RegistrationDeadline { get; init; }
    public int Capacity { get; init; }
    public int AvailableSeats { get; init; }
    public EventStatus Status { get; init; }

    public RegistrationState GetState(DateTime now) =>
        RegistrationStates.Get(Status, EndDate, RegistrationDeadline, AvailableSeats, now);
}

// What the details page shows on top of that.
public class EventDetails : EventCard
{
    public string Description { get; init; } = "";
    public string? Requirements { get; init; }
    public string OrganizerId { get; init; } = "";
    public string Organizer { get; init; } = "";
}
