// Member 2
using System.Security.Claims;
using CampusEvents.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace CampusEvents.Services;

// Adds the full name to the sign-in cookie, so the menu can show it without
// a database query on every page.
public class ApplicationUserClaimsFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>(userManager, roleManager, options)
{
    public const string FullNameClaim = "FullName";

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        identity.AddClaim(new Claim(FullNameClaim, user.FullName));
        return identity;
    }
}
