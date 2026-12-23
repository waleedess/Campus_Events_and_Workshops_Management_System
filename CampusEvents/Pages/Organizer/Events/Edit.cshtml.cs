// Member 4
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Pages.Organizer.Events;

public class EditModel(EventManagementService management, EventService events, CampusClock clock)
    : EventFormPageModel(events)
{
    // The saved event, for its status and registrations. Input holds the form.
    public ManagedEvent Current { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var input = await management.GetInputAsync(id, User);
        if (await LoadAsync(id) is { } stop)
        {
            return stop;
        }

        Input = input!;
        return await FormAsync();
    }

    public Task<IActionResult> OnPostAsync(int id) => SaveAsync(id, publish: false);

    public Task<IActionResult> OnPostPublishAsync(int id) => SaveAsync(id, publish: true);

    // Member 4
    public async Task<IActionResult> OnPostUnpublishAsync(int id)
    {
        if (await LoadAsync(id) is { } stop)
        {
            return stop;
        }

        if (await management.UnpublishAsync(id, User))
        {
            StatusMessage = $"\"{Current.Title}\" is a draft again. Only you and administrators can see it.";
        }
        else
        {
            ErrorMessage = $"\"{Current.Title}\" cannot be unpublished because students are registered. Cancel it instead.";
        }
        return RedirectToPage("Index");
    }

    public async Task<IActionResult> OnPostCancelAsync(int id)
    {
        if (await LoadAsync(id) is { } stop)
        {
            return stop;
        }

        if (await management.CancelAsync(id, User))
        {
            StatusMessage = $"\"{Current.Title}\" was cancelled.";
        }
        else
        {
            ErrorMessage = $"\"{Current.Title}\" could not be cancelled. Only published events can be.";
        }
        return RedirectToPage("Index");
    }

    // Member 4
    private async Task<IActionResult> SaveAsync(int id, bool publish)
    {
        if (await LoadAsync(id) is { } stop)
        {
            return stop;
        }

        if (!ModelState.IsValid)
        {
            return await FormAsync();
        }

        var result = await management.UpdateAsync(id, Input, User, publish);
        if (!result.Success)
        {
            AddErrors(result);
            return await FormAsync();
        }

        StatusMessage = publish
            ? $"\"{Input.Title}\" is published. Students can register now."
            : $"\"{Input.Title}\" was saved.";
        return RedirectToPage("Index");
    }

    // Member 4
    // Returns null when this user may edit the event, or the response to send instead.
    private async Task<IActionResult?> LoadAsync(int id)
    {
        var current = await management.FindAsync(id, User);
        if (current is null)
        {
            return NotFound();
        }

        if (!current.CanEdit(clock.Now))
        {
            ErrorMessage = $"\"{current.Title}\" can no longer be edited, because it is finished or cancelled.";
            return RedirectToPage("Index");
        }

        Current = current;
        return null;
    }
}
