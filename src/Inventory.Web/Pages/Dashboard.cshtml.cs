using Inventory.Web.Models;

namespace Inventory.Web.Pages;

public class DashboardModel(IInventoryService inventory) : PageModel
{
    public DashboardSummary Summary { get; private set; } = new(0, 0);

    public async Task OnGetAsync(CancellationToken ct)
    {
        Summary = await inventory.GetDashboardAsync(ct);
    }
}