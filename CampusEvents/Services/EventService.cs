// Member 3
using System.Security.Claims;
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

public class EventService(ApplicationDbContext db, CampusClock clock)
{
    public const int PageSize = 8;

    public async Task<PagedResult<EventCard>> SearchAsync(EventFilter filter)
    {
        var now = clock.Now;
        var events = db.Events.Where(e => e.Status == EventStatus.Published);

        if (!string.IsNullOrWhiteSpace(filter.Title))
        {
            var title = filter.Title.Trim();
            events = events.Where(e => e.Title.Contains(title));
        }

        if (filter.CategoryId is int categoryId)
        {
            events = events.Where(e => e.CategoryId == categoryId);
        }

        // Without a start date, the catalogue shows what is still ahead.
        if (filter.From is DateOnly firstDay)
        {
            var first = firstDay.ToDateTime(TimeOnly.MinValue);
            events = events.Where(e => e.StartDate >= first);
        }
        else
        {
            events = events.Where(e => e.EndDate > now);
        }

        if (filter.To is DateOnly lastDay)
        {
            var last = lastDay.ToDateTime(TimeOnly.MaxValue);
            events = events.Where(e => e.StartDate <= last);
        }

        if (filter.OpenOnly)
        {
            events = OpenForRegistration(events, now);
        }

        // Count first, so a page number past the end shows the last page.
        var total = await events.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        var page = Math.Clamp(filter.Page, 1, totalPages);

        var items = await ToCards(events.OrderBy(e => e.StartDate).ThenBy(e => e.Id))
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new PagedResult<EventCard>(items, total, page, totalPages);
    }

    // Member 3
    // Open events with the largest share of seats taken.
    public Task<List<EventCard>> GetFillingUpAsync(int count)
    {
        var now = clock.Now;
        var events = OpenForRegistration(db.Events.Where(e => e.Status == EventStatus.Published), now)
            .Where(e => e.ConfirmedCount > 0)
            .OrderByDescending(e => (double)e.ConfirmedCount / e.Capacity)
            .ThenBy(e => e.StartDate);

        return ToCards(events).Take(count).ToListAsync();
    }

    public Task<List<EventCard>> GetUpcomingAsync(int count, List<int> exceptIds)
    {
        var now = clock.Now;
        var events = db.Events
            .Where(e => e.Status == EventStatus.Published && e.StartDate > now)
            .Where(e => !exceptIds.Contains(e.Id))
            .OrderBy(e => e.StartDate)
            .ThenBy(e => e.Id);

        return ToCards(events).Take(count).ToListAsync();
    }

    // Member 3
    // Returns null when the event does not exist or this user may not see it.
    public async Task<EventDetails?> GetDetailsAsync(int id, ClaimsPrincipal user)
    {
        var details = await db.Events
            .Where(e => e.Id == id)
            .Select(e => new EventDetails
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                Requirements = e.Requirements,
                Category = e.Category.Name,
                OrganizerId = e.OrganizerId,
                Organizer = e.Organizer.FullName,
                Venue = e.Venue,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                RegistrationDeadline = e.RegistrationDeadline,
                Capacity = e.Capacity,
                AvailableSeats = e.Capacity - e.ConfirmedCount,
                Status = e.Status
            })
            .FirstOrDefaultAsync();

        // Cancelled events stay visible, so registered students can see what happened.
        if (details is { Status: EventStatus.Draft } && !EventAccess.CanManage(user, details.OrganizerId))
        {
            return null;
        }

        return details;
    }

    // Member 3
    public Task<List<Category>> GetCategoriesAsync()
    {
        return db.Categories.OrderBy(c => c.Name).ToListAsync();
    }

    private static IQueryable<Event> OpenForRegistration(IQueryable<Event> events, DateTime now)
    {
        return events.Where(e => e.RegistrationDeadline > now && e.ConfirmedCount < e.Capacity);
    }

    // Reads only the columns a card shows, not the whole event.
    private static IQueryable<EventCard> ToCards(IQueryable<Event> events)
    {
        return events.Select(e => new EventCard
        {
            Id = e.Id,
            Title = e.Title,
            Category = e.Category.Name,
            Venue = e.Venue,
            StartDate = e.StartDate,
            EndDate = e.EndDate,
            RegistrationDeadline = e.RegistrationDeadline,
            Capacity = e.Capacity,
            AvailableSeats = e.Capacity - e.ConfirmedCount,
            Status = e.Status
        });
    }
}
