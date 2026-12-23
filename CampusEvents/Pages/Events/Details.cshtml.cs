using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Events;

public class DetailsModel(EventService events, CampusClock clock) : PageModel
{
    public EventDetails Event { get; private set; } = null!;
    public RegistrationState State { get; private set; }
    public bool CanEdit { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var details = await events.GetDetailsAsync(id, User);
        if (details is null)
        {
            // The same answer for a missing event and a hidden draft.
            return NotFound();
        }

        Event = details;
        State = details.GetState(clock.Now);
        CanEdit = EventAccess.CanManage(User, details.OrganizerId)
            && State is not (RegistrationState.Cancelled or RegistrationState.Finished);
        return Page();
    }
}
