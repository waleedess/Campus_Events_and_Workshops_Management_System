// Member 2
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Admin.Users;

public class IndexModel(UserAdminService users) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Role { get; set; }

    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageNumber { get; set; } = 1;

    public PagedResult<UserRow> Results { get; private set; } = null!;
    public PaginationModel Pagination { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        Results = await users.ListAsync(Search, Role, PageNumber);

        var query = new Dictionary<string, string>();
        if (!string.IsNullOrWhiteSpace(Search)) query["Search"] = Search;
        if (!string.IsNullOrEmpty(Role)) query["Role"] = Role;
        Pagination = new PaginationModel(Results.Page, Results.TotalPages, query);
    }
}
