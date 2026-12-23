// Member 2
using System.ComponentModel.DataAnnotations;
using CampusEvents.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages.Account;

public class RegisterModel(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ILogger<RegisterModel> logger) : PageModel
{
    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public class InputModel
    {
        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(100, ErrorMessage = "Use at most {1} characters.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(256, ErrorMessage = "Use at most {1} characters.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Choose a password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Type the password again.")]
        [Compare(nameof(Password), ErrorMessage = "The two passwords do not match.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        public string ConfirmPassword { get; set; } = "";
    }

    // Member 2
    public IActionResult OnGet()
    {
        return signInManager.IsSignedIn(User) ? RedirectToPage("/Index") : Page();
    }

    // Member 2
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = new ApplicationUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            FullName = Input.FullName
        };

        var result = await userManager.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            AddErrors(result);
            return Page();
        }

        // Everyone starts as a student. Only an administrator can change this.
        var roleResult = await userManager.AddToRoleAsync(user, Roles.Student);
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            logger.LogError("Could not give a new user the Student role: {Errors}",
                string.Join(" ", roleResult.Errors.Select(e => e.Description)));
            ModelState.AddModelError("", "The account could not be created. Try again in a moment.");
            return Page();
        }

        await signInManager.SignInAsync(user, isPersistent: false);
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/");
    }

    // Member 2
    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            switch (error.Code)
            {
                // The email is also the user name, so both errors appear together.
                case nameof(IdentityErrorDescriber.DuplicateUserName):
                    break;
                case nameof(IdentityErrorDescriber.DuplicateEmail):
                    ModelState.AddModelError("Input.Email", "An account with this email already exists. Log in instead.");
                    break;
                case var code when code.StartsWith("Password"):
                    ModelState.AddModelError("Input.Password", error.Description);
                    break;
                default:
                    ModelState.AddModelError("", error.Description);
                    break;
            }
        }
    }
}
