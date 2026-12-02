using Inventory.Web.Models;
using Inventory.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Inventory.Web.Pages.Products;

public class CreateModel(IInventoryService inventory) : PageModel
{
    [BindProperty]
    public ProductInput Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await inventory.CreateProductAsync(Input, ct);
        if (result.Succeeded)
        {
            TempData["Success"] = "Product created.";
            return RedirectToPage("Details", new { id = result.EntityId });
        }

        AddFailure(result);
        return Page();
    }

    private void AddFailure(OperationResult result)
    {
        var key = result.Failure == FailureKind.DuplicateSku
            ? $"{nameof(Input)}.{nameof(Input.Sku)}"
            : string.Empty;
        ModelState.AddModelError(key, result.Error!);
    }
}
