// Member 4
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Organizer.Events;

public class IndexModel(EventManagementService management, CampusClock clock) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public EventStatus? Status { get; set; }

    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageNumber { get; set; } = 1;

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public PagedResult<ManagedEvent> Results { get; private set; } = null!;
    public PaginationModel Pagination { get; private set; } = null!;
    public DateTime Now { get; } = clock.Now;

    public async Task OnGetAsync()
    {
        Results = await management.ListAsync(User, Status, PageNumber);

        var query = new Dictionary<string, string>();
        if (Status is not null) query["Status"] = Status.Value.ToString();
        Pagination = new PaginationModel(Results.Page, Results.TotalPages, query);
    }
}
