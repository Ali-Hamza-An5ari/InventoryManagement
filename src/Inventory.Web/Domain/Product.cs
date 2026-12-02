namespace Inventory.Web.Domain;

public class Product
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    // Concurrency token: changed by every "Out" movement so that two simultaneous
    // issues against the same product cannot both pass the stock check.
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();

    public ICollection<StockMovement> Movements { get; set; } = new List<StockMovement>();
}
