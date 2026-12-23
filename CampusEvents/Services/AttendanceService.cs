// Member 5
using System.Security.Claims;
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

public class AttendanceService(ApplicationDbContext db, CampusClock clock)
{
    public const int PageSize = 50;

    // The page checks that the user may manage this event before calling this.
    public async Task<PagedResult<Participant>> GetParticipantsAsync(int eventId, int page)
    {
        var confirmed = Confirmed(eventId);
        var total = await confirmed.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await confirmed
            .OrderBy(r => r.Student.FullName)
            .ThenBy(r => r.Id)
            .Select(r => new Participant
            {
                RegistrationId = r.Id,
                FullName = r.Student.FullName,
                Email = r.Student.Email ?? "",
                Attendance = r.Attendance == null ? null : (AttendanceStatus?)r.Attendance.AttendanceStatus
            })
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new PagedResult<Participant>(items, total, page, totalPages);
    }

    // Member 5
    public async Task<AttendanceSummary> GetSummaryAsync(int eventId)
    {
        var confirmed = Confirmed(eventId);
        var total = await confirmed.CountAsync();
        var attended = await confirmed.CountAsync(r =>
            r.Attendance != null && r.Attendance.AttendanceStatus == AttendanceStatus.Attended);
        var absent = await confirmed.CountAsync(r =>
            r.Attendance != null && r.Attendance.AttendanceStatus == AttendanceStatus.Absent);

        return new AttendanceSummary(attended, absent, total - attended - absent);
    }

    // Member 5
    // Marks maps a registration id to attended or absent.
    public async Task<AttendanceResult> SaveAsync(
        int eventId, IReadOnlyDictionary<int, AttendanceStatus> marks, ClaimsPrincipal user)
    {
        var now = clock.Now;
        var canRecord = await db.Events
            .ManageableBy(user)
            .AnyAsync(e => e.Id == eventId && e.Status == EventStatus.Published && e.StartDate <= now);
        if (!canRecord)
        {
            return AttendanceResult.NotAllowed;
        }

        // Only confirmed participants of this event are loaded, so ids from another
        // event or from a cancelled registration are ignored.
        var ids = marks.Keys.ToList();
        var registrations = await Confirmed(eventId)
            .Where(r => ids.Contains(r.Id))
            .Include(r => r.Attendance)
            .ToListAsync();

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
        foreach (var registration in registrations)
        {
            var status = marks[registration.Id];
            if (registration.Attendance?.AttendanceStatus == status)
            {
                continue;
            }

            // A correction updates the existing record instead of adding a second one.
            registration.Attendance ??= new Attendance();
            registration.Attendance.AttendanceStatus = status;
            registration.Attendance.RecordedAt = now;
            registration.Attendance.RecordedById = userId;
        }

        try
        {
            await db.SaveChangesAsync();
            return AttendanceResult.Saved;
        }
        catch (DbUpdateException)
        {
            // Two people marked the same student for the first time at the same moment.
            // The unique index kept one record, and this save was undone completely.
            return AttendanceResult.Conflict;
        }
    }

    // Member 5
    private IQueryable<EventRegistration> Confirmed(int eventId)
    {
        return db.EventRegistrations.Where(r =>
            r.EventId == eventId && r.Status == RegistrationStatus.Confirmed);
    }
}

public enum AttendanceResult
{
    Saved,
    NotAllowed,
    Conflict
}

public record AttendanceSummary(int Attended, int Absent, int NotRecorded);

public class Participant
{
    public int RegistrationId { get; init; }
    public string FullName { get; init; } = "";
    public string Email { get; init; } = "";
    public AttendanceStatus? Attendance { get; init; }
}
