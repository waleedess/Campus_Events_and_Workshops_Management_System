// Member 1
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusEvents.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    // Matches the id in the server log, so a reported error can be found there.
    public string RequestId => Activity.Current?.Id ?? HttpContext.TraceIdentifier;
}
