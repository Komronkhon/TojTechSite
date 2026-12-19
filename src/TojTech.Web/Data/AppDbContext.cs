using Microsoft.EntityFrameworkCore;
using TojTech.Web.Models;

namespace TojTech.Web.Data;

/// <summary>
/// Контекст базы данных EF Core: описывает таблицы и связи между ними.
/// Создаётся контейнером DI один раз на HTTP-запрос (Scoped).
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasIndex(c => c.Slug).IsUnique();
        });

        modelBuilder.Entity<Brand>(entity =>
        {
            entity.HasIndex(b => b.Name).IsUnique();
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Products_Price", "\"Price\" > 0");
                t.HasCheckConstraint("CK_Products_Stock", "\"Stock\" >= 0");
            });
            entity.HasIndex(p => p.Sku).IsUnique();
            entity.HasIndex(p => p.Name);
            entity.Property(p => p.Price).HasPrecision(12, 2);
            entity.Property(p => p.OldPrice).HasPrecision(12, 2);

            // uint + IsRowVersion → провайдер Npgsql использует системный столбец xmin
            entity.Property(p => p.Version).IsRowVersion();

            entity.HasOne(p => p.Category)
                  .WithMany(c => c.Products)
                  .HasForeignKey(p => p.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(p => p.Brand)
                  .WithMany(b => b.Products)
                  .HasForeignKey(p => p.BrandId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasIndex(o => o.CreatedAt);
            // Два одновременных изменения статуса: второе не пройдёт, и товар не вернётся на склад дважды
            entity.Property(o => o.Status).IsConcurrencyToken();
            entity.Property(o => o.Total).HasPrecision(12, 2);
            entity.Property(o => o.DeliveryCost).HasPrecision(12, 2);

            entity.HasOne(o => o.User)
                  .WithMany(u => u.Orders)
                  .HasForeignKey(o => o.UserId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable(t => t.HasCheckConstraint("CK_OrderItems_Quantity", "\"Quantity\" > 0"));
            entity.Property(i => i.UnitPrice).HasPrecision(12, 2);

            entity.HasOne(i => i.Order)
                  .WithMany(o => o.Items)
                  .HasForeignKey(i => i.OrderId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(i => i.Product)
                  .WithMany()
                  .HasForeignKey(i => i.ProductId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
