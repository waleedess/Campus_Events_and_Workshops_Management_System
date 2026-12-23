// Member 1
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class StatusModel : PageModel
{
    [FromRoute]
    public int Code { get; set; }

    public string Heading => Code switch
    {
        404 => "Page not found",
        403 => "You do not have access to this page",
        _ => "This request could not be completed"
    };

    public string Message => Code switch
    {
        404 => "The page may have moved, or the address may be mistyped.",
        403 => "Your account does not have the role this page needs.",
        _ => "Go back and try again."
    };
}
