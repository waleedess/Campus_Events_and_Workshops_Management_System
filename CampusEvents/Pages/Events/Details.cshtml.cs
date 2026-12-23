// Member 3
using System.Security.Claims;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Events;

public class DetailsModel(EventService events, RegistrationService registrations, CampusClock clock) : PageModel
{
    public EventDetails Event { get; private set; } = null!;
    public RegistrationState State { get; private set; }
    public bool CanManage { get; private set; }
    public bool CanEdit { get; private set; }
    public bool IsRegistered { get; private set; }

    // The button disappears at the same moment the service starts refusing.
    public bool CanCancel => IsRegistered && State is RegistrationState.Open or RegistrationState.Full;

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    // Member 3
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
        CanManage = EventAccess.CanManage(User, details.OrganizerId);
        CanEdit = CanManage
            && State is not (RegistrationState.Cancelled or RegistrationState.Finished);
        IsRegistered = User.IsInRole(Roles.Student)
            && await registrations.IsRegisteredAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Page();
    }

    // Member 5
    public async Task<IActionResult> OnPostRegisterAsync(int id)
    {
        // Anyone can open this page, so the action checks the role itself.
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToPage("/Account/Login", new { ReturnUrl = Url.Page("/Events/Details", new { id }) });
        }
        if (!User.IsInRole(Roles.Student))
        {
            return Forbid();
        }

        // The student is always the signed-in user, never an id from the form.
        var result = await registrations.RegisterAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        switch (result)
        {
            case RegisterResult.NotFound:
                return NotFound();
            case RegisterResult.Registered:
                StatusMessage = "You are registered. See you there!";
                break;
            case RegisterResult.AlreadyRegistered:
                StatusMessage = "You are already registered for this event.";
                break;
            case RegisterResult.Full:
                ErrorMessage = "The last seat was just taken, so you are not registered.";
                break;
            case RegisterResult.DeadlinePassed:
                ErrorMessage = "Registration has closed, so you are not registered.";
                break;
            case RegisterResult.EventCancelled:
                ErrorMessage = "This event was cancelled, so you are not registered.";
                break;
        }
        return RedirectToPage(new { id });
    }
}
