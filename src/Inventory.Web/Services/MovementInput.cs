namespace Inventory.Web.Services;

public sealed class MovementInput
{
    [Display(Name = "Movement")]
    public MovementType Type { get; set; } = MovementType.In;

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be a positive whole number.")]
    public int Quantity { get; set; } = 1;

    [StringLength(500)]
    public string? Note { get; set; }
}
