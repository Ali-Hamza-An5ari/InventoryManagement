using Inventory.Web.Models;
using Inventory.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Inventory.Web.Pages.Products;

public class DetailsModel(IInventoryService inventory) : PageModel
{
    public ProductDetails Product { get; private set; } = null!;

    [BindProperty]
    public MovementInput Movement { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken ct)
    {
        return await LoadProductAsync(id, ct) ? Page() : NotFound();
    }

    public async Task<IActionResult> OnPostMovementAsync(int id, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await inventory.RecordMovementAsync(id, Movement.Type, Movement.Quantity, Movement.Note, ct);
            if (result.Failure == FailureKind.NotFound)
            {
                return NotFound();
            }

            if (result.Succeeded)
            {
                TempData["Success"] = "Movement recorded.";
                return RedirectToPage(new { id });
            }

            ModelState.AddModelError($"{nameof(Movement)}.{nameof(Movement.Quantity)}", result.Error!);
        }

        return await LoadProductAsync(id, ct) ? Page() : NotFound();
    }

    public async Task<IActionResult> OnPostSetActiveAsync(int id, bool active, CancellationToken ct)
    {
        var result = await inventory.SetActiveAsync(id, active, ct);
        if (result.Failure == FailureKind.NotFound)
        {
            return NotFound();
        }

        if (result.Succeeded)
        {
            TempData["Success"] = active ? "Product reactivated." : "Product deactivated.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToPage(new { id });
    }

    private async Task<bool> LoadProductAsync(int id, CancellationToken ct)
    {
        var details = await inventory.GetProductDetailsAsync(id, ct);
        if (details is null)
        {
            return false;
        }

        Product = details;
        return true;
    }
}
