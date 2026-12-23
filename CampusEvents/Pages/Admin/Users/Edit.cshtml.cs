// Member 2
using System.Security.Claims;
using CampusEvents.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Admin.Users;

public class EditModel(UserAdminService users) : PageModel
{
    [TempData]
    public string? StatusMessage { get; set; }

    [TempData]
    public string? ErrorMessage { get; set; }

    public UserRow Account { get; private set; } = null!;
    public int UpcomingEvents { get; private set; }
    public int UpcomingRegistrations { get; private set; }
    public bool IsSelf => Account.Id == CurrentUserId;

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> OnGetAsync(string id)
    {
        var account = await users.FindAsync(id);
        if (account is null)
        {
            return NotFound();
        }

        Account = account;
        (UpcomingEvents, UpcomingRegistrations) = await users.CountActivityAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostRoleAsync(string id, string? role) =>
        Finish(id, await users.ChangeRoleAsync(id, role, CurrentUserId), $"The role is now {role}.");

    public async Task<IActionResult> OnPostLockAsync(string id) =>
        Finish(id, await users.LockAsync(id, CurrentUserId), "The account is locked.");

    public async Task<IActionResult> OnPostUnlockAsync(string id) =>
        Finish(id, await users.UnlockAsync(id), "The account is unlocked.");

    private RedirectToPageResult Finish(string id, string? error, string success)
    {
        ErrorMessage = error;
        StatusMessage = error is null ? success : null;
        return RedirectToPage(new { id });
    }
}
