using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Inventory.Web.Pages;

[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public string Heading { get; private set; } = "Something went wrong";
    public string Message { get; private set; } = "An unexpected error occurred. Please try again.";

    public void OnGet(int? code)
    {
        if (code == StatusCodes.Status404NotFound)
        {
            Heading = "Not found";
            Message = "The page or record you asked for does not exist.";
        }
    }
}
