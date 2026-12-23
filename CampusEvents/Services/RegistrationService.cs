// Member 5
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

public class RegistrationService(ApplicationDbContext db, CampusClock clock)
{
    public const int PageSize = 10;

    public async Task<RegisterResult> RegisterAsync(int eventId, string studentId)
    {
        var now = clock.Now;
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Claim a seat first. The database checks and counts in one statement, and
        // makes other students wait until this transaction ends. Two people can
        // therefore never take the same last seat.
        var claimed = await db.Events
            .Where(e => e.Id == eventId
                && e.Status == EventStatus.Published
                && e.RegistrationDeadline > now
                && e.ConfirmedCount < e.Capacity)
            .ExecuteUpdateAsync(set => set.SetProperty(e => e.ConfirmedCount, e => e.ConfirmedCount + 1));

        if (claimed == 0)
        {
            await transaction.RollbackAsync();
            return await ExplainRefusalAsync(eventId, studentId, now);
        }

        // Member 5
        // A student who cancelled earlier gets the same row back.
        var reactivated = await db.EventRegistrations
            .Where(r => r.EventId == eventId
                && r.StudentId == studentId
                && r.Status == RegistrationStatus.Cancelled)
            .ExecuteUpdateAsync(set => set
                .SetProperty(r => r.Status, RegistrationStatus.Confirmed)
                .SetProperty(r => r.RegistrationDate, now));

        if (reactivated == 0)
        {
            if (await IsRegisteredAsync(eventId, studentId))
            {
                // Rolling back returns the seat claimed above.
                await transaction.RollbackAsync();
                return RegisterResult.AlreadyRegistered;
            }

            db.EventRegistrations.Add(new EventRegistration
            {
                EventId = eventId,
                StudentId = studentId,
                RegistrationDate = now,
                Status = RegistrationStatus.Confirmed
            });
            await db.SaveChangesAsync();
        }

        await transaction.CommitAsync();
        return RegisterResult.Registered;
    }

    // Member 5
    // Allowed until the registration deadline, while others can still take the seat.
    public async Task<bool> CancelAsync(int eventId, string studentId)
    {
        var now = clock.Now;
        await using var transaction = await db.Database.BeginTransactionAsync();

        // The event row comes first here too. Taking locks in the same order as
        // RegisterAsync prevents deadlocks.
        var returned = await db.Events
            .Where(e => e.Id == eventId
                && e.Status == EventStatus.Published
                && e.RegistrationDeadline > now
                && e.ConfirmedCount > 0)
            .ExecuteUpdateAsync(set => set.SetProperty(e => e.ConfirmedCount, e => e.ConfirmedCount - 1));

        var cancelled = returned == 0 ? 0 : await db.EventRegistrations
            .Where(r => r.EventId == eventId
                && r.StudentId == studentId
                && r.Status == RegistrationStatus.Confirmed)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.Status, RegistrationStatus.Cancelled));

        if (cancelled == 0)
        {
            // Too late, or this student was not registered. The count is restored.
            await transaction.RollbackAsync();
            return false;
        }

        await transaction.CommitAsync();
        return true;
    }

    public Task<bool> IsRegisteredAsync(int eventId, string studentId)
    {
        return db.EventRegistrations.AnyAsync(r => r.EventId == eventId
            && r.StudentId == studentId
            && r.Status == RegistrationStatus.Confirmed);
    }

    // Member 5
    // Events still ahead, soonest first. Includes cancelled events, so the student notices.
    public Task<List<StudentRegistration>> GetCurrentAsync(string studentId)
    {
        var now = clock.Now;
        return ToItems(db.EventRegistrations
                .Where(r => r.StudentId == studentId
                    && r.Status == RegistrationStatus.Confirmed
                    && r.Event.EndDate > now)
                .OrderBy(r => r.Event.StartDate)
                .ThenBy(r => r.Id))
            .ToListAsync();
    }

    // Past events and registrations the student cancelled, newest first.
    public async Task<PagedResult<StudentRegistration>> GetHistoryAsync(string studentId, int page)
    {
        var now = clock.Now;
        var history = db.EventRegistrations.Where(r => r.StudentId == studentId
            && (r.Status == RegistrationStatus.Cancelled || r.Event.EndDate <= now));

        var total = await history.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await ToItems(history
                .OrderByDescending(r => r.Event.StartDate)
                .ThenBy(r => r.Id))
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new PagedResult<StudentRegistration>(items, total, page, totalPages);
    }

    // Member 5
    private async Task<RegisterResult> ExplainRefusalAsync(int eventId, string studentId, DateTime now)
    {
        if (await IsRegisteredAsync(eventId, studentId))
        {
            return RegisterResult.AlreadyRegistered;
        }

        var found = await db.Events
            .Where(e => e.Id == eventId && e.Status != EventStatus.Draft)
            .Select(e => new { e.Status, e.RegistrationDeadline })
            .FirstOrDefaultAsync();

        return found switch
        {
            null => RegisterResult.NotFound,
            { Status: EventStatus.Cancelled } => RegisterResult.EventCancelled,
            _ when found.RegistrationDeadline <= now => RegisterResult.DeadlinePassed,
            _ => RegisterResult.Full
        };
    }

    private static IQueryable<StudentRegistration> ToItems(IQueryable<EventRegistration> registrations)
    {
        return registrations.Select(r => new StudentRegistration
        {
            EventId = r.EventId,
            Title = r.Event.Title,
            Venue = r.Event.Venue,
            StartDate = r.Event.StartDate,
            EndDate = r.Event.EndDate,
            RegistrationDeadline = r.Event.RegistrationDeadline,
            EventStatus = r.Event.Status,
            Status = r.Status,
            Attendance = r.Attendance == null ? null : (AttendanceStatus?)r.Attendance.AttendanceStatus
        });
    }
}

// Member 5
public enum RegisterResult
{
    Registered,
    AlreadyRegistered,
    Full,
    DeadlinePassed,
    EventCancelled,
    NotFound
}

// A row on the student's My registrations page.
public class StudentRegistration
{
    public int EventId { get; init; }
    public string Title { get; init; } = "";
    public string Venue { get; init; } = "";
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
    public DateTime RegistrationDeadline { get; init; }
    public EventStatus EventStatus { get; init; }
    public RegistrationStatus Status { get; init; }
    public AttendanceStatus? Attendance { get; init; }

    public bool CanCancel(DateTime now) => Status == RegistrationStatus.Confirmed
        && EventStatus == EventStatus.Published
        && RegistrationDeadline > now;
}
