// Member 3
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages;

public class IndexModel(EventService events) : PageModel
{
    public List<EventCard> FillingUp { get; private set; } = [];
    public List<EventCard> Upcoming { get; private set; } = [];

    public async Task OnGetAsync()
    {
        FillingUp = await events.GetFillingUpAsync(2);
        Upcoming = await events.GetUpcomingAsync(4, FillingUp.Select(e => e.Id).ToList());
    }
}
