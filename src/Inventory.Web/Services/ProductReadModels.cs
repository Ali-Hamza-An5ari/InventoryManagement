namespace Inventory.Web.Services;

public sealed record ProductStockSummary(
    int Id,
    string Sku,
    string Name,
    int ReorderLevel,
    bool IsActive,
    int CurrentStock)
{
    public bool IsLowStock => CurrentStock <= ReorderLevel;
}

public sealed record MovementEntry(
    int Id,
    MovementType Type,
    int Quantity,
    string? Note,
    DateTime CreatedUtc,
    int BalanceAfter);

public sealed record ProductDetails(
    int Id,
    string Sku,
    string Name,
    string? Description,
    int ReorderLevel,
    bool IsActive,
    DateTime CreatedUtc,
    int CurrentStock,
    IReadOnlyList<MovementEntry> Movements)
{
    public bool IsLowStock => CurrentStock <= ReorderLevel;
}

public record DashboardSummary(int TotalSkus, int LowStockCount);