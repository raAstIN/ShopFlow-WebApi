using ShopFlow.Models;
using Microsoft.EntityFrameworkCore;

namespace ShopFlow.Data;

/// <summary>
/// DbContext اصلی پروژه برای اتصال به پایگاه داده SQLite
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SQLite نوع decimal را به صورت TEXT ذخیره می‌کند و مرتب‌سازی روی آن پشتیبانی نمی‌شود،
        // بنابراین برای قیمت‌ها از تبدیل به double استفاده می‌کنیم.
        modelBuilder.Entity<Product>()
            .Property(p => p.Price)
            .HasConversion<double>();

        modelBuilder.Entity<Order>()
            .Property(o => o.TotalPrice)
            .HasConversion<double>();

        // ذخیره enumها به صورت رشته در پایگاه داده
        modelBuilder.Entity<User>()
            .Property(u => u.Role)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<Order>()
            .Property(o => o.Status)
            .HasConversion<string>()
            .HasMaxLength(20);

        modelBuilder.Entity<Product>()
            .HasIndex(p => p.Name);

        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();
    }
}
