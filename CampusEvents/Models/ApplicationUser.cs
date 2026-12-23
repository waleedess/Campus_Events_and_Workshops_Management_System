// Member 2
using Microsoft.AspNetCore.Identity;

namespace CampusEvents.Models;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = "";
}
