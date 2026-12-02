using Inventory.Web.Domain;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Web.Data;

public class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(product =>
        {
            product.Property(p => p.Sku).HasMaxLength(50).IsRequired();
            product.Property(p => p.Name).HasMaxLength(200).IsRequired();
            product.Property(p => p.Description).HasMaxLength(1000);
            product.Property(p => p.ConcurrencyStamp).IsConcurrencyToken();
            product.HasIndex(p => p.Sku).IsUnique();
        });

        modelBuilder.Entity<StockMovement>(movement =>
        {
            movement.Property(m => m.Note).HasMaxLength(500);
            movement.HasOne(m => m.Product)
                .WithMany(p => p.Movements)
                .HasForeignKey(m => m.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            movement.HasIndex(m => new { m.ProductId, m.CreatedUtc });
        });
    }
}
