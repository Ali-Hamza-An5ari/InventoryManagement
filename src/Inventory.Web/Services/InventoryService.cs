using Inventory.Web.Models;

namespace Inventory.Web.Services;

public sealed class InventoryService(InventoryDbContext db, TimeProvider clock) : IInventoryService
{
    private const int MaxMovementAttempts = 5;

    public async Task<IReadOnlyList<ProductStockSummary>> GetProductsAsync(
        string? search, bool includeInactive, CancellationToken ct = default)
    {
        var query = db.Products.AsNoTracking();

        if (!includeInactive)
        {
            query = query.Where(p => p.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(p => EF.Functions.Like(p.Sku, pattern) || EF.Functions.Like(p.Name, pattern));
        }

        return await query
            .OrderBy(p => p.Name)
            .Select(p => new ProductStockSummary(
                p.Id,
                p.Sku,
                p.Name,
                p.ReorderLevel,
                p.IsActive,
                p.Movements
                    .Sum(m => m.Type == MovementType.In ? m.Quantity : -m.Quantity)))
            .ToListAsync(ct);
    }

    public async Task<ProductDetails?> GetProductDetailsAsync(int productId, CancellationToken ct = default)
    {
        var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null)
        {
            return null;
        }

        var movements = await db.StockMovements.AsNoTracking()
            .Where(m => m.ProductId == productId)
            .OrderBy(m => m.CreatedUtc)
            .ThenBy(m => m.Id)
            .ToListAsync(ct);

        var history = BuildHistory(movements);
        var currentStock = history.Count == 0 ? 0 : history[^1].BalanceAfter;

        return new ProductDetails(
            product.Id, product.Sku, product.Name, product.Description,
            product.ReorderLevel, product.IsActive, product.CreatedUtc, currentStock, history);
    }

    public async Task<ProductInput?> GetProductInputAsync(int productId, CancellationToken ct = default)
    {
        return await db.Products.AsNoTracking()
            .Where(p => p.Id == productId)
            .Select(p => new ProductInput
            {
                Sku = p.Sku,
                Name = p.Name,
                Description = p.Description,
                ReorderLevel = p.ReorderLevel
            })
            .FirstOrDefaultAsync(ct);
    }

    public Task<int> GetCurrentStockAsync(int productId, CancellationToken ct = default)
    {
        return db.StockMovements
            .Where(m => m.ProductId == productId)
            .SumAsync(m => m.Type == MovementType.In ? m.Quantity : -m.Quantity, ct);
    }

    public async Task<OperationResult> CreateProductAsync(ProductInput input, CancellationToken ct = default)
    {
        var sku = NormalizeSku(input.Sku);
        if (await SkuExistsAsync(sku, excludingProductId: null, ct))
        {
            return DuplicateSku(sku);
        }

        var product = new Product
        {
            Sku = sku,
            Name = input.Name.Trim(),
            Description = CleanOptional(input.Description),
            ReorderLevel = input.ReorderLevel,
            CreatedUtc = clock.GetUtcNow().UtcDateTime
        };
        db.Products.Add(product);

        try
        {
            await db.SaveChangesAsync(ct);
            return OperationResult.Success(product.Id);
        }
        catch (DbUpdateException)
        {
            // Two simultaneous creates can both pass the check above; the unique index decides.
            db.ChangeTracker.Clear();
            if (await SkuExistsAsync(sku, excludingProductId: null, ct))
            {
                return DuplicateSku(sku);
            }

            throw;
        }
    }

    public async Task<OperationResult> UpdateProductAsync(int productId, ProductInput input, CancellationToken ct = default)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null)
        {
            return NotFound();
        }

        var sku = NormalizeSku(input.Sku);
        if (await SkuExistsAsync(sku, productId, ct))
        {
            return DuplicateSku(sku);
        }

        product.Sku = sku;
        product.Name = input.Name.Trim();
        product.Description = CleanOptional(input.Description);
        product.ReorderLevel = input.ReorderLevel;

        try
        {
            await db.SaveChangesAsync(ct);
            return OperationResult.Success(productId);
        }
        catch (DbUpdateConcurrencyException)
        {
            return StaleProduct();
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            if (await SkuExistsAsync(sku, productId, ct))
            {
                return DuplicateSku(sku);
            }

            throw;
        }
    }

    public async Task<OperationResult> SetActiveAsync(int productId, bool isActive, CancellationToken ct = default)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null)
        {
            return NotFound();
        }

        product.IsActive = isActive;

        try
        {
            await db.SaveChangesAsync(ct);
            return OperationResult.Success(productId);
        }
        catch (DbUpdateConcurrencyException)
        {
            return StaleProduct();
        }
    }

    public async Task<OperationResult> RecordMovementAsync(
        int productId, MovementType type, int quantity, string? note, CancellationToken ct = default)
    {
        if (!Enum.IsDefined(type))
        {
            return OperationResult.Fail(FailureKind.Validation, "Unknown movement type.");
        }

        if (quantity <= 0)
        {
            return OperationResult.Fail(FailureKind.Validation, "Quantity must be a positive whole number.");
        }

        for (var attempt = 0; attempt < MaxMovementAttempts; attempt++)
        {
            var outcome = await TryRecordMovementAsync(productId, type, quantity, note, ct);
            if (outcome is not null)
            {
                return outcome;
            }
        }

        return OperationResult.Fail(
            FailureKind.Conflict,
            "This product is being updated by other requests right now. Please try again.");
    }
    
    public async Task<DashboardSummary> GetDashboardAsync(CancellationToken ct = default)
    {
        var products = await GetProductsAsync(search: null, includeInactive: false, ct);
        return new DashboardSummary(products.Count, products.Count(p => p.IsLowStock));
    }
    
    // Returns null when another request won the race and the caller should retry.
    private async Task<OperationResult?> TryRecordMovementAsync(
        int productId, MovementType type, int quantity, string? note, CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null)
        {
            return NotFound();
        }

        if (!product.IsActive)
        {
            return OperationResult.Fail(
                FailureKind.Validation,
                "This product is inactive. Reactivate it before recording movements.");
        }

        if (type == MovementType.Out)
        {
            var available = await GetCurrentStockAsync(productId, ct);
            if (quantity > available)
            {
                return OperationResult.Fail(
                    FailureKind.Validation,
                    $"Cannot issue {quantity}: only {available} in stock.");
            }

            // Only issues can break the "never below zero" rule, so only they bump the stamp.
            // Of two concurrent issues, the second UPDATE matches zero rows and EF throws.
            product.ConcurrencyStamp = Guid.NewGuid();
        }

        var movement = new StockMovement
        {
            ProductId = product.Id,
            Type = type,
            Quantity = quantity,
            Note = CleanOptional(note),
            CreatedUtc = clock.GetUtcNow().UtcDateTime
        };
        db.StockMovements.Add(movement);

        try
        {
            await db.SaveChangesAsync(ct);
            return OperationResult.Success(movement.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return null;
        }
    }

    private static List<MovementEntry> BuildHistory(IEnumerable<StockMovement> movements)
    {
        var history = new List<MovementEntry>();
        var balance = 0;

        foreach (var movement in movements)
        {
            balance += movement.SignedQuantity;
            history.Add(new MovementEntry(
                movement.Id, movement.Type, movement.Quantity, movement.Note, movement.CreatedUtc, balance));
        }

        return history;
    }

    private Task<bool> SkuExistsAsync(string sku, int? excludingProductId, CancellationToken ct)
    {
        return db.Products.AnyAsync(p => p.Sku == sku && p.Id != excludingProductId, ct);
    }

    private static string NormalizeSku(string sku) => sku.Trim().ToUpperInvariant();

    private static string? CleanOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static OperationResult NotFound() =>
        OperationResult.Fail(FailureKind.NotFound, "Product not found.");

    private static OperationResult DuplicateSku(string sku) =>
        OperationResult.Fail(FailureKind.DuplicateSku, $"SKU '{sku}' is already in use.");

    private static OperationResult StaleProduct() =>
        OperationResult.Fail(
            FailureKind.Conflict,
            "This product was changed by someone else. Reload the page and try again.");
}
