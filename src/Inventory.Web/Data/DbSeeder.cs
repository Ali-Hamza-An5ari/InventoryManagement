using Inventory.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Web.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(InventoryDbContext db, TimeProvider clock)
    {
        if (await db.Products.AnyAsync())
        {
            return;
        }

        var now = clock.GetUtcNow().UtcDateTime;

        db.Products.AddRange(
            Create(now, "LAP-001", "Laptop stand", "Adjustable aluminium stand", 5, true,
                (MovementType.In, 20, "Initial delivery", 35),
                (MovementType.Out, 12, "Office rollout", 10),
                (MovementType.Out, 4, "Replacement orders", 3)),
            Create(now, "MOU-002", "Wireless mouse", null, 10, true,
                (MovementType.In, 50, "Initial delivery", 30),
                (MovementType.Out, 18, "Team onboarding", 12),
                (MovementType.Out, 6, "Replacement orders", 2)),
            Create(now, "KEY-003", "Mechanical keyboard", "Hot-swappable switches", 8, true,
                (MovementType.In, 15, "Initial delivery", 28),
                (MovementType.Out, 7, "Developer upgrades", 6)),
            Create(now, "CAB-004", "USB-C cable 1m", null, 25, true,
                (MovementType.In, 100, "Bulk purchase", 40),
                (MovementType.Out, 60, "Desk kits", 8)),
            Create(now, "MON-005", "27-inch monitor", "QHD IPS panel", 3, true,
                (MovementType.In, 6, "Initial delivery", 25),
                (MovementType.Out, 6, "New hires", 5)),
            Create(now, "DOC-006", "Docking station", "Discontinued model", 2, false,
                (MovementType.In, 5, "Initial delivery", 60),
                (MovementType.Out, 5, "Clearance", 20)));

        await db.SaveChangesAsync();
    }

    private static Product Create(
        DateTime now,
        string sku,
        string name,
        string? description,
        int reorderLevel,
        bool isActive,
        params (MovementType Type, int Quantity, string Note, int DaysAgo)[] movements)
    {
        var product = new Product
        {
            Sku = sku,
            Name = name,
            Description = description,
            ReorderLevel = reorderLevel,
            IsActive = isActive,
            CreatedUtc = now.AddDays(-movements.Max(m => m.DaysAgo) - 1)
        };

        foreach (var movement in movements)
        {
            product.Movements.Add(new StockMovement
            {
                Type = movement.Type,
                Quantity = movement.Quantity,
                Note = movement.Note,
                CreatedUtc = now.AddDays(-movement.DaysAgo)
            });
        }

        return product;
    }
}
