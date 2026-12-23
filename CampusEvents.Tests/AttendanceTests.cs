// Member 5
using CampusEvents.Models;
using CampusEvents.Services;

namespace CampusEvents.Tests;

[Collection(DatabaseFixture.Collection)]
public class AttendanceTests(DatabaseFixture database)
{
    [Fact]
    public async Task Attendance_is_saved_and_a_correction_updates_the_same_record()
    {
        var eventId = await AddStartedEventAsync();
        var registration = await database.AddRegistrationAsync(eventId);

        Assert.Equal(AttendanceResult.Saved, await database.SaveAttendanceAsync(
            eventId, database.Organizer, (registration, AttendanceStatus.Absent)));
        Assert.Equal(AttendanceResult.Saved, await database.SaveAttendanceAsync(
            eventId, database.Organizer, (registration, AttendanceStatus.Attended)));

        var saved = Assert.Single(await database.GetAttendanceAsync(registration));
        Assert.Equal(AttendanceStatus.Attended, saved);
    }

    [Fact]
    public async Task Only_confirmed_participants_of_this_event_are_marked()
    {
        var eventId = await AddStartedEventAsync();
        var cancelled = await database.AddRegistrationAsync(eventId, RegistrationStatus.Cancelled);
        var elsewhere = await database.AddRegistrationAsync(await AddStartedEventAsync());

        await database.SaveAttendanceAsync(eventId, database.Organizer,
            (cancelled, AttendanceStatus.Attended), (elsewhere, AttendanceStatus.Attended));

        Assert.Empty(await database.GetAttendanceAsync(cancelled));
        Assert.Empty(await database.GetAttendanceAsync(elsewhere));
    }

    [Fact]
    public async Task Attendance_cannot_be_recorded_before_the_event_starts()
    {
        var eventId = await database.AddEventAsync(capacity: 5);
        var registration = await database.AddRegistrationAsync(eventId);

        Assert.Equal(AttendanceResult.NotAllowed, await database.SaveAttendanceAsync(
            eventId, database.Organizer, (registration, AttendanceStatus.Attended)));
        Assert.Empty(await database.GetAttendanceAsync(registration));
    }

    [Fact]
    public async Task Another_organizer_cannot_record_attendance()
    {
        var eventId = await AddStartedEventAsync();
        var registration = await database.AddRegistrationAsync(eventId);
        var stranger = DatabaseFixture.SignedIn((await database.AddStudentsAsync(1))[0], Roles.Organizer);

        Assert.Equal(AttendanceResult.NotAllowed, await database.SaveAttendanceAsync(
            eventId, stranger, (registration, AttendanceStatus.Attended)));
        Assert.Empty(await database.GetAttendanceAsync(registration));
    }

    private Task<int> AddStartedEventAsync() =>
        database.AddEventAsync(capacity: 5, deadlineInHours: -24, startInHours: -1);
}
