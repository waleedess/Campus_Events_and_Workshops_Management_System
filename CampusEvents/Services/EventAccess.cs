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
}
