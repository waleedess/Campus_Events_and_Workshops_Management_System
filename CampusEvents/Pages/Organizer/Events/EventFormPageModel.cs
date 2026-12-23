// Member 4
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusEvents.Pages.Organizer.Events;

// What the Create and Edit pages have in common.
public abstract class EventFormPageModel(EventService events) : PageModel
{
    [BindProperty]
    public EventInput Input { get; set; } = new();

    // Shown on the list after saving.
    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    protected async Task<IActionResult> FormAsync()
    {
        ViewData["Categories"] = new SelectList(
            await events.GetCategoriesAsync(), nameof(Category.Id), nameof(Category.Name));
        return Page();
    }

    protected void AddErrors(SaveResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Field == "" ? "" : $"Input.{error.Field}", error.Message);
        }
    }
}
