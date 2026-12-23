// Member 2
using System.ComponentModel.DataAnnotations;
using CampusEvents.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Account;

public class ProfileModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string Email { get; private set; } = "";
    public string Role { get; private set; } = "";

    [TempData]
    public string? StatusMessage { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(100, ErrorMessage = "Use at most {1} characters.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Phone(ErrorMessage = "Enter a valid phone number.")]
        [StringLength(20, ErrorMessage = "Use at most {1} characters.")]
        [Display(Name = "Phone number (optional)")]
        public string? PhoneNumber { get; set; }
    }

    // Member 2
    public async Task<IActionResult> OnGetAsync()
    {
        // Always the signed-in user: no id is accepted from the request.
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        Input = new InputModel { FullName = user.FullName, PhoneNumber = user.PhoneNumber };
        await LoadAccountAsync(user);
        return Page();
    }

    // Member 2
    public async Task<IActionResult> OnPostAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await LoadAccountAsync(user);
            return Page();
        }

        user.FullName = Input.FullName;
        user.PhoneNumber = Input.PhoneNumber;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }
            await LoadAccountAsync(user);
            return Page();
        }

        // Puts the new name in the cookie, so the menu shows it straight away.
        await signInManager.RefreshSignInAsync(user);
        StatusMessage = "Your profile was saved.";
        return RedirectToPage();
    }

    // Member 2
    private async Task LoadAccountAsync(ApplicationUser user)
    {
        Email = user.Email ?? "";
        Role = string.Join(", ", await userManager.GetRolesAsync(user));
    }
}
