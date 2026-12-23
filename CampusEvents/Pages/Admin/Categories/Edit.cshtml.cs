// Member 4
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Admin.Categories;

// Adds a category when the address has no id, and edits one when it has.
public class EditModel(CategoryService categories) : PageModel
{
    [BindProperty]
    public CategoryInput Input { get; set; } = new();

    [TempData]
    public string? StatusMessage { get; set; }

    public bool IsNew { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        IsNew = id is null;
        if (id is not null)
        {
            var input = await categories.GetInputAsync(id.Value);
            if (input is null)
            {
                return NotFound();
            }
            Input = input;
        }
        return Page();
    }

    // Member 4
    public async Task<IActionResult> OnPostAsync(int? id)
    {
        IsNew = id is null;
        if (id is not null && await categories.GetInputAsync(id.Value) is null)
        {
            return NotFound();
        }

        if (ModelState.IsValid && await categories.SaveAsync(id, Input) is { } error)
        {
            ModelState.AddModelError("Input.Name", error);
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        StatusMessage = $"\"{Input.Name.Trim()}\" was saved.";
        return RedirectToPage("Index");
    }
}
