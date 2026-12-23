// Member 4
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Admin.Categories;

public class IndexModel(CategoryService categories) : PageModel
{
    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public List<CategoryRow> Categories { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Categories = await categories.ListAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (await categories.DeleteAsync(id))
        {
            StatusMessage = "The category was deleted.";
        }
        else
        {
            ErrorMessage = "This category cannot be deleted, because events use it.";
        }
        return RedirectToPage();
    }
}
