// Member 4
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;

namespace CampusEvents.Pages.Organizer.Events;

public class CreateModel(EventManagementService management, EventService events) : EventFormPageModel(events)
{
    public Task<IActionResult> OnGetAsync() => FormAsync();

    public Task<IActionResult> OnPostAsync() => SaveAsync(publish: false);

    public Task<IActionResult> OnPostPublishAsync() => SaveAsync(publish: true);

    private async Task<IActionResult> SaveAsync(bool publish)
    {
        if (!ModelState.IsValid)
        {
            return await FormAsync();
        }

        var result = await management.CreateAsync(Input, User, publish);
        if (!result.Success)
        {
            AddErrors(result);
            return await FormAsync();
        }

        StatusMessage = publish
            ? $"\"{Input.Title}\" is published. Students can register now."
            : $"\"{Input.Title}\" was saved as a draft.";
        return RedirectToPage("Index");
    }
}
