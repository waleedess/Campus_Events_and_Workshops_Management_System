// Member 4
using System.Security.Claims;
using CampusEvents.Data;
using CampusEvents.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Services;

// Creating and changing events. Every method starts from ManageableBy(user), so
// an organizer can never read or change another organizer's event.
public class EventManagementService(ApplicationDbContext db, CampusClock clock)
{
    public const int PageSize = 10;

    public async Task<PagedResult<ManagedEvent>> ListAsync(ClaimsPrincipal user, EventStatus? status, int page)
    {
        var events = db.Events.ManageableBy(user);
        if (status is not null)
        {
            events = events.Where(e => e.Status == status);
        }

        var total = await events.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await events
            .OrderByDescending(e => e.StartDate)
            .ThenBy(e => e.Id)
            .Select(e => new ManagedEvent
            {
                Id = e.Id,
                Title = e.Title,
                Organizer = e.Organizer.FullName,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                Capacity = e.Capacity,
                ConfirmedCount = e.ConfirmedCount,
                Status = e.Status
            })
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return new PagedResult<ManagedEvent>(items, total, page, totalPages);
    }

    // Member 4
    public Task<ManagedEvent?> FindAsync(int id, ClaimsPrincipal user)
    {
        return db.Events
            .ManageableBy(user)
            .Where(e => e.Id == id)
            .Select(e => new ManagedEvent
            {
                Id = e.Id,
                Title = e.Title,
                Organizer = e.Organizer.FullName,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                Capacity = e.Capacity,
                ConfirmedCount = e.ConfirmedCount,
                Status = e.Status
            })
            .FirstOrDefaultAsync();
    }

    public Task<EventInput?> GetInputAsync(int id, ClaimsPrincipal user)
    {
        return db.Events
            .ManageableBy(user)
            .Where(e => e.Id == id)
            .Select(e => new EventInput
            {
                Title = e.Title,
                CategoryId = e.CategoryId,
                Description = e.Description,
                Requirements = e.Requirements,
                Venue = e.Venue,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                RegistrationDeadline = e.RegistrationDeadline,
                Capacity = e.Capacity
            })
            .FirstOrDefaultAsync();
    }

    // Member 4
    // The input has already passed the checks in EventInput.
    public async Task<SaveResult> CreateAsync(EventInput input, ClaimsPrincipal user, bool publish)
    {
        var errors = await CheckAsync(input, currentStart: null, confirmedCount: 0, publish);
        if (errors.Count > 0)
        {
            return new SaveResult(errors);
        }

        db.Events.Add(new Event
        {
            Title = input.Title,
            CategoryId = input.CategoryId!.Value,
            Description = input.Description,
            Requirements = input.Requirements,
            Venue = input.Venue,
            StartDate = input.StartDate!.Value,
            EndDate = input.EndDate!.Value,
            RegistrationDeadline = input.RegistrationDeadline!.Value,
            Capacity = input.Capacity!.Value,
            OrganizerId = user.FindFirstValue(ClaimTypes.NameIdentifier)!,
            Status = publish ? EventStatus.Published : EventStatus.Draft
        });
        await db.SaveChangesAsync();
        return new SaveResult([]);
    }

    // Member 4
    // Publish applies to drafts only. A published event stays published.
    public async Task<SaveResult> UpdateAsync(int id, EventInput input, ClaimsPrincipal user, bool publish)
    {
        var current = await FindAsync(id, user);
        if (current is null || !current.CanEdit(clock.Now))
        {
            return new SaveResult([new FieldError("", "This event can no longer be edited.")]);
        }

        publish = publish && current.Status == EventStatus.Draft;
        var errors = await CheckAsync(input, current.StartDate, current.ConfirmedCount, publish);
        if (errors.Count > 0)
        {
            return new SaveResult(errors);
        }

        var newStatus = publish ? EventStatus.Published : current.Status;

        // One statement checks and saves together. If a student registers or the
        // status changes in the meantime, no row matches and nothing is overwritten.
        var saved = await db.Events
            .ManageableBy(user)
            .Where(e => e.Id == id
                && e.Status == current.Status
                && e.ConfirmedCount <= input.Capacity!.Value)
            .ExecuteUpdateAsync(set => set
                .SetProperty(e => e.Title, input.Title)
                .SetProperty(e => e.CategoryId, input.CategoryId!.Value)
                .SetProperty(e => e.Description, input.Description)
                .SetProperty(e => e.Requirements, input.Requirements)
                .SetProperty(e => e.Venue, input.Venue)
                .SetProperty(e => e.StartDate, input.StartDate!.Value)
                .SetProperty(e => e.EndDate, input.EndDate!.Value)
                .SetProperty(e => e.RegistrationDeadline, input.RegistrationDeadline!.Value)
                .SetProperty(e => e.Capacity, input.Capacity!.Value)
                .SetProperty(e => e.Status, newStatus));

        return saved == 1
            ? new SaveResult([])
            : new SaveResult([new FieldError("", "The event changed while you were editing it. Check the values and save again.")]);
    }

    // Member 4
    // Only while nobody is registered: students must not lose sight of an event.
    public async Task<bool> UnpublishAsync(int id, ClaimsPrincipal user)
    {
        var now = clock.Now;
        return await db.Events
            .ManageableBy(user)
            .Where(e => e.Id == id
                && e.Status == EventStatus.Published
                && e.ConfirmedCount == 0
                && e.EndDate > now)
            .ExecuteUpdateAsync(set => set.SetProperty(e => e.Status, EventStatus.Draft)) == 1;
    }

    // Final. Registrations are kept, so students still see the event as cancelled.
    public async Task<bool> CancelAsync(int id, ClaimsPrincipal user)
    {
        var now = clock.Now;
        return await db.Events
            .ManageableBy(user)
            .Where(e => e.Id == id
                && e.Status == EventStatus.Published
                && e.EndDate > now)
            .ExecuteUpdateAsync(set => set.SetProperty(e => e.Status, EventStatus.Cancelled)) == 1;
    }

    // Member 4
    // Rules that need the clock or the database.
    private async Task<List<FieldError>> CheckAsync(
        EventInput input, DateTime? currentStart, int confirmedCount, bool publish)
    {
        var now = clock.Now;
        var errors = new List<FieldError>();

        if (!await db.Categories.AnyAsync(c => c.Id == input.CategoryId))
        {
            errors.Add(new FieldError(nameof(input.CategoryId), "Choose a category from the list."));
        }

        // An event that is already running may keep its original start time.
        if (input.StartDate <= now && (publish || input.StartDate != currentStart))
        {
            errors.Add(new FieldError(nameof(input.StartDate), "Choose a start time in the future."));
        }

        if (publish && input.RegistrationDeadline <= now)
        {
            errors.Add(new FieldError(nameof(input.RegistrationDeadline),
                "Choose a time in the future, so students can register."));
        }

        if (input.EndDate <= now)
        {
            errors.Add(new FieldError(nameof(input.EndDate), "Choose an end time in the future."));
        }

        if (input.Capacity < confirmedCount)
        {
            errors.Add(new FieldError(nameof(input.Capacity),
                $"Already registered: {confirmedCount}. The number of seats cannot be lower than that."));
        }

        return errors;
    }
}
