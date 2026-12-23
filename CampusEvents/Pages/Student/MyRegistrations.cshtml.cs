// Member 5
using System.Security.Claims;
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Student;

public class MyRegistrationsModel(RegistrationService registrations, CampusClock clock) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageNumber { get; set; } = 1;

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public List<StudentRegistration> Current { get; private set; } = [];
    public PagedResult<StudentRegistration> History { get; private set; } = null!;
    public PaginationModel Pagination { get; private set; } = null!;
    public DateTime Now { get; } = clock.Now;

    private string StudentId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task OnGetAsync()
    {
        Current = await registrations.GetCurrentAsync(StudentId);
        History = await registrations.GetHistoryAsync(StudentId, PageNumber);
        Pagination = new PaginationModel(History.Page, History.TotalPages, new Dictionary<string, string>());
    }

    public async Task<IActionResult> OnPostCancelAsync(int eventId)
    {
        if (await registrations.CancelAsync(eventId, StudentId))
        {
            StatusMessage = "Your registration was cancelled.";
        }
        else
        {
            ErrorMessage = "This registration can no longer be cancelled.";
        }
        return RedirectToPage();
    }
}
