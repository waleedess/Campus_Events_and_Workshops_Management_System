// Member 2
using CampusEvents.Models;
using CampusEvents.Services;

namespace CampusEvents.Tests;

[Collection(DatabaseFixture.Collection)]
public class ReportTests(DatabaseFixture database)
{
    [Fact]
    public async Task Reports_count_registrations_seats_and_attendance()
    {
        var before = await GetSummaryAsync();

        // A finished event: one attended, one absent, one not marked, one cancelled.
        var finished = await database.AddEventAsync(capacity: 10, deadlineInHours: -72, startInHours: -48);
        var attended = await database.AddRegistrationAsync(finished);
        var absent = await database.AddRegistrationAsync(finished);
        await database.AddRegistrationAsync(finished);
        await database.AddRegistrationAsync(finished, RegistrationStatus.Cancelled);
        await database.SaveAttendanceAsync(finished, database.Organizer,
            (attended, AttendanceStatus.Attended), (absent, AttendanceStatus.Absent));

        // An open event with 6 of 7 seats left, and a draft that must not add seats.
        await database.AddRegistrationAsync(await database.AddEventAsync(capacity: 7));
        await database.AddEventAsync(capacity: 100, status: EventStatus.Draft);

        var after = await GetSummaryAsync();
        Assert.Equal(1, after.FinishedEvents - before.FinishedEvents);
        Assert.Equal(1, after.UpcomingEvents - before.UpcomingEvents);
        Assert.Equal(1, after.DraftEvents - before.DraftEvents);
        Assert.Equal(4, after.Registrations - before.Registrations);
        Assert.Equal(1, after.CancelledRegistrations - before.CancelledRegistrations);
        Assert.Equal(6, after.SeatsLeft - before.SeatsLeft);
        Assert.Equal(1, after.Attended - before.Attended);
        Assert.Equal(1, after.Absent - before.Absent);

        await database.UseAsync<ReportService>(async reports =>
        {
            var categories = await reports.GetCategoriesAsync();
            Assert.Equal(after.Registrations, categories.Sum(c => c.Registrations));

            // The oldest event is on the last page.
            var page = await reports.GetAttendanceAsync(page: 1000);
            var row = page.Items.Single(e => e.EventId == finished);
            Assert.Equal((3, 1, 1, 1), (row.Registered, row.Attended, row.Absent, row.NotMarked));
        });
    }

    private async Task<ReportSummary> GetSummaryAsync()
    {
        ReportSummary summary = null!;
        await database.UseAsync<ReportService>(async reports => summary = await reports.GetSummaryAsync());
        return summary;
    }
}
