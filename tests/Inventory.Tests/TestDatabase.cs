using Inventory.Web.Data;
using Inventory.Web.Domain;
using Inventory.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Tests;

// A real SQLite file (not the in-memory provider) so unique indexes and
// concurrency tokens behave exactly as they do in the app.
public sealed class TestDatabase : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"inventory-tests-{Guid.NewGuid():N}.db");
    private readonly DbContextOptions<InventoryDbContext> _options;

    public TestDatabase()
    {
        _options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseSqlite($"Data Source={_path}")
            .Options;

        using var db = new InventoryDbContext(_options);
        db.Database.EnsureCreated();
    }

    public InventoryService CreateService() => new(new InventoryDbContext(_options), TimeProvider.System);

    public async Task<int> CreateProductAsync(string sku = "SKU-1", int reorderLevel = 0, int initialStock = 0)
    {
        var service = CreateService();
        var created = await service.CreateProductAsync(
            new ProductInput { Sku = sku, Name = "Test product", ReorderLevel = reorderLevel });

        if (initialStock > 0)
        {
            await service.RecordMovementAsync(created.EntityId, MovementType.In, initialStock, null);
        }

        return created.EntityId;
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }
}
