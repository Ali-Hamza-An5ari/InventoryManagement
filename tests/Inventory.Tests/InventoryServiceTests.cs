using Inventory.Web.Domain;
using Inventory.Web.Models;
using Inventory.Web.Services;

namespace Inventory.Tests;

public sealed class InventoryServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly InventoryService _service;

    public InventoryServiceTests()
    {
        _service = _database.CreateService();
    }

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task NewProduct_HasZeroStock()
    {
        var productId = await _database.CreateProductAsync();

        Assert.Equal(0, await _service.GetCurrentStockAsync(productId));
    }

    [Fact]
    public async Task CurrentStock_IsTotalReceivedMinusTotalIssued()
    {
        var productId = await _database.CreateProductAsync();

        await _service.RecordMovementAsync(productId, MovementType.In, 10, null);
        await _service.RecordMovementAsync(productId, MovementType.Out, 3, null);
        await _service.RecordMovementAsync(productId, MovementType.In, 5, null);
        await _service.RecordMovementAsync(productId, MovementType.Out, 2, null);

        Assert.Equal(10, await _service.GetCurrentStockAsync(productId));
    }

    [Fact]
    public async Task Issue_ExceedingStock_IsRejectedAndReportsAvailableQuantity()
    {
        var productId = await _database.CreateProductAsync(initialStock: 5);

        var result = await _service.RecordMovementAsync(productId, MovementType.Out, 6, null);

        Assert.False(result.Succeeded);
        Assert.Equal(FailureKind.Validation, result.Failure);
        Assert.Contains("only 5 in stock", result.Error);
        Assert.Equal(5, await _service.GetCurrentStockAsync(productId));
    }

    [Fact]
    public async Task Issue_EqualToStock_IsAllowedAndLeavesZero()
    {
        var productId = await _database.CreateProductAsync(initialStock: 5);

        var result = await _service.RecordMovementAsync(productId, MovementType.Out, 5, null);

        Assert.True(result.Succeeded);
        Assert.Equal(0, await _service.GetCurrentStockAsync(productId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Movement_WithNonPositiveQuantity_IsRejected(int quantity)
    {
        var productId = await _database.CreateProductAsync(initialStock: 5);

        var result = await _service.RecordMovementAsync(productId, MovementType.In, quantity, null);

        Assert.Equal(FailureKind.Validation, result.Failure);
        Assert.Equal(5, await _service.GetCurrentStockAsync(productId));
    }

    [Fact]
    public async Task Movement_ForUnknownProduct_ReturnsNotFound()
    {
        var result = await _service.RecordMovementAsync(999, MovementType.In, 1, null);

        Assert.Equal(FailureKind.NotFound, result.Failure);
    }

    [Fact]
    public async Task Movement_ForInactiveProduct_IsRejected()
    {
        var productId = await _database.CreateProductAsync(initialStock: 5);
        await _service.SetActiveAsync(productId, false);

        var result = await _service.RecordMovementAsync(productId, MovementType.Out, 1, null);

        Assert.Equal(FailureKind.Validation, result.Failure);
    }

    [Fact]
    public async Task CreateProduct_WithDuplicateSku_IgnoringCaseAndWhitespace_ReturnsFriendlyError()
    {
        await _database.CreateProductAsync(sku: "ABC-1");

        var result = await _service.CreateProductAsync(
            new ProductInput { Sku = "  abc-1 ", Name = "Another" });

        Assert.Equal(FailureKind.DuplicateSku, result.Failure);
        Assert.Contains("already in use", result.Error);
    }

    [Fact]
    public async Task UpdateProduct_CanKeepItsOwnSku()
    {
        var productId = await _database.CreateProductAsync(sku: "ABC-1");

        var result = await _service.UpdateProductAsync(
            productId, new ProductInput { Sku = "abc-1", Name = "Renamed", ReorderLevel = 4 });

        Assert.True(result.Succeeded);
    }
    [Fact]
    public async Task Dashboard_CountsActiveProductsAndThoseAtOrBelowReorderLevel()
    {
        await _database.CreateProductAsync("LOW-1", reorderLevel: 5, initialStock: 3);
        await _database.CreateProductAsync("AT-1", reorderLevel: 5, initialStock: 5);
        await _database.CreateProductAsync("OK-1", reorderLevel: 5, initialStock: 10);
        var inactiveId = await _database.CreateProductAsync("OFF-1", reorderLevel: 5, initialStock: 1);
        await _service.SetActiveAsync(inactiveId, false);

        var summary = await _service.GetDashboardAsync();

        Assert.Equal(3, summary.TotalSkus);
        Assert.Equal(2, summary.LowStockCount);
    }
}
