// Member 3
namespace CampusEvents.Models;

// Data for Pages/Shared/_Pagination.cshtml. Query holds the values to keep in each link.
public record PaginationModel(int Page, int TotalPages, IReadOnlyDictionary<string, string> Query)
{
    // At most two page numbers on each side of the current one.
    public int First => Math.Max(1, Page - 2);
    public int Last => Math.Min(TotalPages, Page + 2);

    // Named "p" because Razor Pages already uses "page" for the page's own path.
    public Dictionary<string, string> RouteFor(int page) => new(Query) { ["p"] = page.ToString() };
}
