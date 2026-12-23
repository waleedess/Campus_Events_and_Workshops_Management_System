// Member 4
using System.Security.Claims;
using CampusEvents.Models;

namespace CampusEvents.Services;

public static class EventAccess
{
    // Having the Organizer role is not enough: it must be the organizer's own event.
    public static bool CanManage(ClaimsPrincipal user, string organizerId)
    {
        return user.IsInRole(Roles.Administrator)
            || (user.IsInRole(Roles.Organizer)
                && user.FindFirstValue(ClaimTypes.NameIdentifier) == organizerId);
    }

    // The same rule as a query filter: other people's events simply are not found.
    public static IQueryable<Event> ManageableBy(this IQueryable<Event> events, ClaimsPrincipal user)
    {
        if (user.IsInRole(Roles.Administrator))
        {
            return events;
        }

        var userId = user.IsInRole(Roles.Organizer)
            ? user.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;
        return events.Where(e => userId != null && e.OrganizerId == userId);
    }
}
