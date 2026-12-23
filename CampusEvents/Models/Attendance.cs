// Member 1
namespace CampusEvents.Models;

public class Attendance
{
    public int Id { get; set; }
    public AttendanceStatus AttendanceStatus { get; set; }
    public DateTime RecordedAt { get; set; }

    public int EventRegistrationId { get; set; }
    public EventRegistration EventRegistration { get; set; } = null!;

    public string RecordedById { get; set; } = "";
    public ApplicationUser RecordedBy { get; set; } = null!;
}

public enum AttendanceStatus
{
    Attended,
    Absent
}
