// Member 1
namespace CampusEvents.Services;

// The one place that decides what time it is on campus, whatever time zone
// the server runs in. Use it instead of DateTime.Now for every date rule.
public class CampusClock(TimeProvider timeProvider)
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById("Africa/Cairo");

    public DateTime Now => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), Zone).DateTime;
}
