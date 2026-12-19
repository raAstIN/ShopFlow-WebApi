using ShopFlow.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ShopFlow.Data;

/// <summary>
/// ایجاد پایگاه داده و درج داده‌های نمونه در اولین اجرا
/// </summary>
public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<User> hasher)
    {
        await db.Database.MigrateAsync();

        if (await db.Users.AnyAsync())
            return;

        var admin = new User
        {
            Id = 1,
            FullName = "مدیر سیستم",
            Email = "admin@shopflow.local",
            Role = UserRole.Admin,
            CreatedAt = new DateTime(2026, 12, 18, 8, 0, 0, DateTimeKind.Utc)
        };
        admin.PasswordHash = hasher.HashPassword(admin, "Admin@1234");

        var customer = new User
        {
            Id = 2,
            FullName = "کاربر نمونه",
            Email = "user@shopflow.local",
            Role = UserRole.Customer,
            CreatedAt = new DateTime(2026, 12, 18, 8, 5, 0, DateTimeKind.Utc)
        };
        customer.PasswordHash = hasher.HashPassword(customer, "User@1234");

        db.Users.AddRange(admin, customer);

        db.Products.AddRange(
            new Product { Id = 1, Name = "لپ‌تاپ", Category = "Digital", Price = 45_000_000, Stock = 10 },
            new Product { Id = 2, Name = "موبایل", Category = "Digital", Price = 25_000_000, Stock = 25 },
            new Product { Id = 3, Name = "کتاب برنامه‌نویسی", Category = "Book", Price = 450_000, Stock = 100 },
            new Product { Id = 4, Name = "هدفون", Category = "Digital", Price = 3_500_000, Stock = 0 }
        );

        db.Orders.Add(new Order
        {
            Id = 1,
            UserId = 2,
            ProductId = 1,
            Quantity = 1,
            TotalPrice = 45_000_000,
            Status = OrderStatus.Paid,
            CreatedAt = new DateTime(2026, 12, 18, 9, 0, 0, DateTimeKind.Utc)
        });

        await db.SaveChangesAsync();
    }
}
