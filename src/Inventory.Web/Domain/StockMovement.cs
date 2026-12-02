namespace Inventory.Web.Domain;

public class StockMovement
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public MovementType Type { get; set; }
    public int Quantity { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedUtc { get; set; }

    public int SignedQuantity => Type == MovementType.In ? Quantity : -Quantity;
}
