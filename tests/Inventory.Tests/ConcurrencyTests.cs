using Inventory.Web.Domain;
using Inventory.Web.Services;

namespace Inventory.Tests;

public sealed class ConcurrencyTests
{
    [Fact]
    public async Task SimultaneousIssues_NeverTakeStockBelowZero()
    {
        using var database = new TestDatabase();
        var productId = await database.CreateProductAsync(initialStock: 10);

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            Task.Run(() => database.CreateService()
                .RecordMovementAsync(productId, MovementType.Out, 4, null))));

        Assert.Equal(2, results.Count(r => r.Succeeded));
        Assert.All(results.Where(r => !r.Succeeded), r => Assert.Equal(FailureKind.Validation, r.Failure));
        Assert.Equal(2, await database.CreateService().GetCurrentStockAsync(productId));
    }

    [Fact]
    public async Task SimultaneousCreates_WithSameSku_YieldExactlyOneProduct()
    {
        using var database = new TestDatabase();

        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ =>
            Task.Run(() => database.CreateService()
                .CreateProductAsync(new ProductInput { Sku = "DUP-1", Name = "Race" }))));

        Assert.Equal(1, results.Count(r => r.Succeeded));
        Assert.All(results.Where(r => !r.Succeeded), r => Assert.Equal(FailureKind.DuplicateSku, r.Failure));
    }
}
