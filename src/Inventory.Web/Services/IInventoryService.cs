using Inventory.Web.Models;

namespace Inventory.Web.Services;

public interface IInventoryService
{
    Task<IReadOnlyList<ProductStockSummary>> GetProductsAsync(string? search, bool includeInactive, CancellationToken ct = default);

    Task<ProductDetails?> GetProductDetailsAsync(int productId, CancellationToken ct = default);

    Task<ProductInput?> GetProductInputAsync(int productId, CancellationToken ct = default);

    Task<int> GetCurrentStockAsync(int productId, CancellationToken ct = default);

    Task<OperationResult> CreateProductAsync(ProductInput input, CancellationToken ct = default);

    Task<OperationResult> UpdateProductAsync(int productId, ProductInput input, CancellationToken ct = default);

    Task<OperationResult> SetActiveAsync(int productId, bool isActive, CancellationToken ct = default);

    Task<OperationResult> RecordMovementAsync(int productId, MovementType type, int quantity, string? note, CancellationToken ct = default);
    Task<DashboardSummary> GetDashboardAsync(CancellationToken ct = default);
}
