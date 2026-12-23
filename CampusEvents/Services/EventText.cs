// Member 3
using CampusEvents.Models;

namespace CampusEvents.Services;

// Turns dates and seat counts into the same words on every page.
public static class EventText
{
    public static string Day(DateTime date) => date.ToString("dddd, d MMMM yyyy");

    public static string Time(DateTime date) => date.ToString("h:mm tt");

    public static string DayAndTime(DateTime date) => $"{date:ddd, d MMM yyyy}, {Time(date)}";

    // One time range, with the end date added when the event runs past midnight.
    public static string Times(DateTime start, DateTime end) => start.Date == end.Date
        ? $"{Time(start)} to {Time(end)}"
        : $"{Time(start)} to {DayAndTime(end)}";

    public static string Seats(RegistrationState state, int available, int capacity) => state switch
    {
        RegistrationState.Open when available == 1 => "1 seat left",
        RegistrationState.Open => $"{available} of {capacity} seats left",
        RegistrationState.Full => "Full",
        RegistrationState.Closed => "Registration closed",
        RegistrationState.Finished => "Finished",
        RegistrationState.Cancelled => "Cancelled",
        _ => "Draft"
    };
}
