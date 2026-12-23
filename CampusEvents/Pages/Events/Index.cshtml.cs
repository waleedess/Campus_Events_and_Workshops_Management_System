// Member 3
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace CampusEvents.Pages.Events;

public class IndexModel(EventService events) : PageModel
{
    // The filters live in the address, so a search can be bookmarked or shared.
    [BindProperty(SupportsGet = true)]
    public string? Title { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? CategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? From { get; set; }

    [BindProperty(SupportsGet = true)]
    public DateOnly? To { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool Open { get; set; }

    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageNumber { get; set; } = 1;

    public SelectList Categories { get; private set; } = null!;
    public PagedResult<EventCard> Results { get; private set; } = null!;
    public PaginationModel Pagination { get; private set; } = null!;

    public bool HasFilters => Query().Count > 0;
    public bool DatesReversed => From > To;

    // Member 3
    public async Task OnGetAsync()
    {
        Categories = new SelectList(await events.GetCategoriesAsync(), nameof(Category.Id), nameof(Category.Name));
        Results = await events.SearchAsync(new EventFilter(Title, CategoryId, From, To, Open, PageNumber));
        Pagination = new PaginationModel(Results.Page, Results.TotalPages, Query());
    }

    // Member 3
    private Dictionary<string, string> Query()
    {
        var query = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(Title)) query["Title"] = Title;
        if (CategoryId is not null) query["CategoryId"] = CategoryId.Value.ToString();
        if (From is not null) query["From"] = From.Value.ToString("yyyy-MM-dd");
        if (To is not null) query["To"] = To.Value.ToString("yyyy-MM-dd");
        if (Open) query["Open"] = "true";
        return query;
    }
}
