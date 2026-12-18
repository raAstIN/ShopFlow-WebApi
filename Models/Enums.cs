namespace ShopFlow.Models;

/// <summary>
/// نقش‌های کاربری در سیستم
/// </summary>
public enum UserRole
{
    Customer = 1,
    Admin = 2
}

/// <summary>
/// وضعیت‌های چرخه عمر سفارش
/// </summary>
public enum OrderStatus
{
    Pending = 1,
    Paid = 2,
    Shipped = 3,
    Delivered = 4,
    Cancelled = 5
}
