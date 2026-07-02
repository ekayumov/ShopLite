using Microsoft.EntityFrameworkCore;
using ShopLite.Domain.Entities;

namespace ShopLite.Infrastructure.Data;

/// <summary>
/// Контекст базы данных приложения.
/// Через него EF Core работает с таблицами PostgreSQL.
/// </summary>
public class ShopLiteDbContext : DbContext
{
    public ShopLiteDbContext(DbContextOptions<ShopLiteDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Применяет все классы конфигураций из текущей сборки:
        // CategoryConfiguration, ProductConfiguration и т.д.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShopLiteDbContext).Assembly);
    }
}