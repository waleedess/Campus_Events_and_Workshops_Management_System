// Member 5
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Tests;

[Collection(DatabaseFixture.Collection)]
public class RegistrationTests(DatabaseFixture database)
{
    [Fact]
    public async Task Twenty_students_and_one_seat_gives_exactly_one_registration()
    {
        var eventId = await database.AddEventAsync(capacity: 1);
        var students = await database.AddStudentsAsync(20);

        var results = await AtOnceAsync(students.Select(s => (Func<Task<RegisterResult>>)(() => database.RegisterAsync(eventId, s))));

        Assert.Equal(1, results.Count(r => r == RegisterResult.Registered));
        Assert.Equal(19, results.Count(r => r == RegisterResult.Full));
        Assert.Equal((1, 1, 1), await database.CountAsync(eventId));
    }

    [Fact]
    public async Task Ten_clicks_by_one_student_take_one_seat()
    {
        var eventId = await database.AddEventAsync(capacity: 5);
        var student = (await database.AddStudentsAsync(1))[0];

        var results = await AtOnceAsync(Enumerable.Repeat(() => database.RegisterAsync(eventId, student), 10));

        Assert.Equal(1, results.Count(r => r == RegisterResult.Registered));
        Assert.Equal(9, results.Count(r => r == RegisterResult.AlreadyRegistered));
        Assert.Equal((1, 1, 1), await database.CountAsync(eventId));
    }

    // Member 5
    [Fact]
    public async Task Ten_cancel_clicks_return_one_seat()
    {
        var eventId = await database.AddEventAsync(capacity: 5);
        var students = await database.AddStudentsAsync(2);
        foreach (var student in students)
        {
            await database.RegisterAsync(eventId, student);
        }

        var results = await AtOnceAsync(Enumerable.Repeat(() => database.CancelAsync(eventId, students[0]), 10));

        Assert.Equal(1, results.Count(cancelled => cancelled));
        Assert.Equal((1, 1, 2), await database.CountAsync(eventId));
    }

    [Fact]
    public async Task Registering_and_cancelling_at_once_keeps_the_count_correct()
    {
        var eventId = await database.AddEventAsync(capacity: 10);
        var students = await database.AddStudentsAsync(30);
        var leaving = students.Take(10).ToList();
        foreach (var student in leaving)
        {
            await database.RegisterAsync(eventId, student);
        }

        await AtOnceAsync(
            leaving.Select(s => (Func<Task<bool>>)(() => database.CancelAsync(eventId, s)))
            .Concat(students.Skip(10).Select(s => (Func<Task<bool>>)(async () =>
                await database.RegisterAsync(eventId, s) == RegisterResult.Registered))));

        var (counter, confirmed, _) = await database.CountAsync(eventId);
        Assert.Equal(confirmed, counter);
        Assert.InRange(counter, 0, 10);
    }

    [Fact]
    public async Task Cancelling_and_registering_again_reuses_the_same_row()
    {
        var eventId = await database.AddEventAsync(capacity: 1);
        var student = (await database.AddStudentsAsync(1))[0];

        Assert.Equal(RegisterResult.Registered, await database.RegisterAsync(eventId, student));
        Assert.True(await database.CancelAsync(eventId, student));
        Assert.Equal((0, 0, 1), await database.CountAsync(eventId));
        Assert.Equal(RegisterResult.Registered, await database.RegisterAsync(eventId, student));
        Assert.Equal((1, 1, 1), await database.CountAsync(eventId));
    }

    // Member 5
    [Theory]
    [InlineData(EventStatus.Cancelled, 24, RegisterResult.EventCancelled)]
    [InlineData(EventStatus.Draft, 24, RegisterResult.NotFound)]
    [InlineData(EventStatus.Published, -1, RegisterResult.DeadlinePassed)]
    public async Task Closed_events_refuse_registration(EventStatus status, int deadlineInHours, RegisterResult expected)
    {
        var eventId = await database.AddEventAsync(5, status, deadlineInHours);
        var student = (await database.AddStudentsAsync(1))[0];

        Assert.Equal(expected, await database.RegisterAsync(eventId, student));
        Assert.Equal((0, 0, 0), await database.CountAsync(eventId));
    }

    [Fact]
    public async Task Cancelling_after_the_deadline_is_refused()
    {
        var eventId = await database.AddEventAsync(capacity: 5);
        var student = (await database.AddStudentsAsync(1))[0];
        await database.RegisterAsync(eventId, student);
        var past = database.Now.AddHours(-1);
        await database.UseDatabaseAsync(db => db.Events
            .Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(set => set.SetProperty(e => e.RegistrationDeadline, past)));

        Assert.False(await database.CancelAsync(eventId, student));
        Assert.Equal((1, 1, 1), await database.CountAsync(eventId));
    }

    [Fact]
    public async Task The_database_itself_refuses_overbooking()
    {
        var eventId = await database.AddEventAsync(capacity: 1);

        var error = await Assert.ThrowsAnyAsync<Exception>(() => database.UseDatabaseAsync(db => db.Events
            .Where(e => e.Id == eventId)
            .ExecuteUpdateAsync(set => set.SetProperty(e => e.ConfirmedCount, 2))));

        Assert.Contains("CK_Events_ConfirmedCount", error.ToString());
    }

    // Member 5
    // Holds every task at a starting line, then releases them together.
    private static async Task<T[]> AtOnceAsync<T>(IEnumerable<Func<Task<T>>> actions)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = actions.Select(action => Task.Run(async () =>
        {
            await start.Task;
            return await action();
        })).ToList();

        start.SetResult();
        return await Task.WhenAll(tasks);
    }
}
