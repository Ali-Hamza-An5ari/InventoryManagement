using System.ComponentModel.DataAnnotations;

namespace Inventory.Web.Services;

public sealed class ProductInput
{
    [Required, StringLength(50)]
    [Display(Name = "SKU")]
    public string Sku { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Reorder level must be zero or greater.")]
    [Display(Name = "Reorder level")]
    public int ReorderLevel { get; set; }
}
