using Inventory.Web.Models;
using Inventory.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Inventory.Web.Pages.Products;

public class EditModel(IInventoryService inventory) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public ProductInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        var input = await inventory.GetProductInputAsync(Id, ct);
        if (input is null)
        {
            return NotFound();
        }

        Input = input;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var result = await inventory.UpdateProductAsync(Id, Input, ct);
        if (result.Failure == FailureKind.NotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            TempData["Success"] = "Product updated.";
            return RedirectToPage("Details", new { id = Id });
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
