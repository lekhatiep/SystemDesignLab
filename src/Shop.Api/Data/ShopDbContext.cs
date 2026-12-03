using Microsoft.EntityFrameworkCore;
using Shop.Api.Modules.Catalog;
using Shop.Api.Modules.Inventory;
using Shop.Api.Modules.Orders;

namespace Shop.Api.Data;

public class ShopDbContext : DbContext
{
    public ShopDbContext(DbContextOptions<ShopDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    public DbSet<InventoryItem> Inventory => Set<InventoryItem>();

    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.HasKey(item => item.ProductId);
            entity.HasOne(item => item.Product)
                .WithOne()
                .HasForeignKey<InventoryItem>(item => item.ProductId);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.Property(order => order.Id).ValueGeneratedNever();
            entity.HasOne<Product>()
                .WithMany()
                .HasForeignKey(order => order.ProductId);
        });
    }
}
