// Member 2
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

// Figures for the administrator's reports page. Cancelled events and drafts are
// counted as events, but left out of the registration, seat and attendance figures.
public class ReportService(ApplicationDbContext db, CampusClock clock)
{
    public const int PageSize = 10;

    public async Task<ReportSummary> GetSummaryAsync()
    {
        var now = clock.Now;
        var published = db.Events.Where(e => e.Status == EventStatus.Published);
        var open = published.Where(e => e.RegistrationDeadline > now);
        var marked = db.Attendances.Where(a => a.EventRegistration.Event.Status == EventStatus.Published);

        return new ReportSummary
        {
            UpcomingEvents = await published.CountAsync(e => e.EndDate > now),
            FinishedEvents = await published.CountAsync(e => e.EndDate <= now),
            DraftEvents = await db.Events.CountAsync(e => e.Status == EventStatus.Draft),
            CancelledEvents = await db.Events.CountAsync(e => e.Status == EventStatus.Cancelled),
            Registrations = await published.SumAsync(e => e.ConfirmedCount),
            CancelledRegistrations = await db.EventRegistrations.CountAsync(r =>
                r.Status == RegistrationStatus.Cancelled && r.Event.Status == EventStatus.Published),
            OpenEvents = await open.CountAsync(),
            OpenSeats = await open.SumAsync(e => e.Capacity),
            OpenSeatsTaken = await open.SumAsync(e => e.ConfirmedCount),
            Attended = await marked.CountAsync(a => a.AttendanceStatus == AttendanceStatus.Attended),
            Absent = await marked.CountAsync(a => a.AttendanceStatus == AttendanceStatus.Absent)
        };
    }

    // Member 2
    public Task<List<CategoryReport>> GetCategoriesAsync()
    {
        var now = clock.Now;
        return db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new CategoryReport
            {
                Name = c.Name,
                UpcomingEvents = c.Events.Count(e => e.Status == EventStatus.Published && e.EndDate > now),
                FinishedEvents = c.Events.Count(e => e.Status == EventStatus.Published && e.EndDate <= now),
                Registrations = c.Events
                    .Where(e => e.Status == EventStatus.Published)
                    .Sum(e => e.ConfirmedCount),
                UpcomingSeats = c.Events
                    .Where(e => e.Status == EventStatus.Published && e.EndDate > now)
                    .Sum(e => e.Capacity),
                UpcomingSeatsTaken = c.Events
                    .Where(e => e.Status == EventStatus.Published && e.EndDate > now)
                    .Sum(e => e.ConfirmedCount)
            })
            .ToListAsync();
    }

    // Member 2
    // Published events that have started, newest first.
    public async Task<PagedResult<AttendanceReport>> GetAttendanceAsync(int page)
    {
        var now = clock.Now;
        var started = db.Events.Where(e => e.Status == EventStatus.Published && e.StartDate <= now);

        var total = await started.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await started
            .OrderByDescending(e => e.StartDate)
            .ThenBy(e => e.Id)
            .Select(e => new AttendanceReport
            {
                EventId = e.Id,
                Title = e.Title,
                StartDate = e.StartDate,
                Registered = e.ConfirmedCount,
                Attended = e.Registrations.Count(r => r.Attendance != null
                    && r.Attendance.AttendanceStatus == AttendanceStatus.Attended),
                Absent = e.Registrations.Count(r => r.Attendance != null
                    && r.Attendance.AttendanceStatus == AttendanceStatus.Absent)
            })
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new PagedResult<AttendanceReport>(items, total, page, totalPages);
    }

    // Member 2
    // A whole-number percentage, or null when there is nothing to divide by.
    public static int? Percent(int part, int whole) =>
        whole == 0 ? null : (int)Math.Round(100.0 * part / whole, MidpointRounding.AwayFromZero);
}

public class ReportSummary
{
    public int UpcomingEvents { get; init; }
    public int FinishedEvents { get; init; }
    public int DraftEvents { get; init; }
    public int CancelledEvents { get; init; }
    public int Registrations { get; init; }
    public int CancelledRegistrations { get; init; }
    public int OpenEvents { get; init; }
    public int OpenSeats { get; init; }
    public int OpenSeatsTaken { get; init; }
    public int Attended { get; init; }
    public int Absent { get; init; }

    public int TotalEvents => UpcomingEvents + FinishedEvents + DraftEvents + CancelledEvents;
    public int SeatsLeft => OpenSeats - OpenSeatsTaken;

    // Of the students who were marked. Unmarked students count neither way.
    public int? AttendanceRate => ReportService.Percent(Attended, Attended + Absent);
}

public class CategoryReport
{
    public string Name { get; init; } = "";
    public int UpcomingEvents { get; init; }
    public int FinishedEvents { get; init; }
    public int Registrations { get; init; }
    public int UpcomingSeats { get; init; }
    public int UpcomingSeatsTaken { get; init; }
}

public class AttendanceReport
{
    public int EventId { get; init; }
    public string Title { get; init; } = "";
    public DateTime StartDate { get; init; }
    public int Registered { get; init; }
    public int Attended { get; init; }
    public int Absent { get; init; }

    public int NotMarked => Registered - Attended - Absent;
    public int? AttendanceRate => ReportService.Percent(Attended, Attended + Absent);
}
