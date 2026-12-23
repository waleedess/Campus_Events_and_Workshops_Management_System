// Member 3
namespace CampusEvents.Models;

public enum RegistrationState
{
    Open,
    Full,
    Closed,
    Finished,
    Cancelled,
    Draft
}

public static class RegistrationStates
{
    // The one place that decides what state an event is in, so every page agrees.
    public static RegistrationState Get(
        EventStatus status, DateTime endDate, DateTime deadline, int availableSeats, DateTime now)
    {
        return status switch
        {
            EventStatus.Draft => RegistrationState.Draft,
            EventStatus.Cancelled => RegistrationState.Cancelled,
            _ when endDate <= now => RegistrationState.Finished,
            _ when deadline <= now => RegistrationState.Closed,
            _ when availableSeats <= 0 => RegistrationState.Full,
            _ => RegistrationState.Open
        };
    }
}
