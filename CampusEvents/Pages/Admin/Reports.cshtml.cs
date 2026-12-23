// Member 2
using CampusEvents.Models;
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Admin;

public class ReportsModel(ReportService reports) : PageModel
{
    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageNumber { get; set; } = 1;

    public ReportSummary Summary { get; private set; } = null!;
    public List<CategoryReport> Categories { get; private set; } = [];
    public PagedResult<AttendanceReport> Attendance { get; private set; } = null!;
    public PaginationModel Pagination { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        Summary = await reports.GetSummaryAsync();
        Categories = await reports.GetCategoriesAsync();
        Attendance = await reports.GetAttendanceAsync(PageNumber);
        Pagination = new PaginationModel(Attendance.Page, Attendance.TotalPages, new Dictionary<string, string>());
    }
}
