// Member 5
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Organizer;

public class AttendanceModel(
    EventManagementService management, AttendanceService attendance, CampusClock clock) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageNumber { get; set; } = 1;

    // Posted as Marks[registration id] = Attended or Absent. Unmarked rows send nothing.
    [BindProperty]
    public Dictionary<int, AttendanceStatus> Marks { get; set; } = [];

    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public ManagedEvent Event { get; private set; } = null!;
    public PagedResult<Participant> Participants { get; private set; } = null!;
    public AttendanceSummary Summary { get; private set; } = null!;
    public PaginationModel Pagination { get; private set; } = null!;
    public bool CanRecord { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var current = await management.FindAsync(id, User);
        if (current is null)
        {
            return NotFound();
        }

        Event = current;
        CanRecord = current.Status == EventStatus.Published && current.StartDate <= clock.Now;
        Participants = await attendance.GetParticipantsAsync(id, PageNumber);
        Summary = await attendance.GetSummaryAsync(id);
        Pagination = new PaginationModel(
            Participants.Page, Participants.TotalPages, new Dictionary<string, string>());
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (await management.FindAsync(id, User) is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid || Marks.Count == 0)
        {
            ErrorMessage = "Mark at least one student as attended or absent, then save.";
            return RedirectToPage(new { id, p = PageNumber });
        }

        switch (await attendance.SaveAsync(id, Marks, User))
        {
            case AttendanceResult.Saved:
                StatusMessage = "Attendance was saved.";
                break;
            case AttendanceResult.NotAllowed:
                ErrorMessage = "Attendance can be recorded once a published event has started.";
                break;
            case AttendanceResult.Conflict:
                ErrorMessage = "Someone else saved attendance at the same time. Check the list and save again.";
                break;
        }
        return RedirectToPage(new { id, p = PageNumber });
    }
}
