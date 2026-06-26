using Microsoft.EntityFrameworkCore;
using OData.Demo.Api.Domain;

namespace OData.Demo.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<OrderLine>().HasKey(ol => new { ol.OrderId, ol.ProductId });

        b.Entity<Product>().Property(p => p.Price).HasPrecision(18, 2);
        b.Entity<OrderLine>().Property(ol => ol.UnitPrice).HasPrecision(18, 2);

        b.Entity<Product>().HasIndex(p => p.Sku).IsUnique();
        b.Entity<Customer>().HasIndex(c => c.Email).IsUnique();
        b.Entity<Category>().HasIndex(c => c.Slug).IsUnique();

        b.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Order>()
            .HasOne(o => o.Customer)
            .WithMany(c => c.Orders)
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<OrderLine>()
            .HasOne(ol => ol.Order)
            .WithMany(o => o.Lines)
            .HasForeignKey(ol => ol.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<OrderLine>()
            .HasOne(ol => ol.Product)
            .WithMany(p => p.OrderLines)
            .HasForeignKey(ol => ol.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
