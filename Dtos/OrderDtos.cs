using System.ComponentModel.DataAnnotations;

namespace ShopFlow.Dtos;

/// <summary>
/// ورودی ثبت سفارش جدید
/// </summary>
public class OrderInput
{
    [Range(1, int.MaxValue, ErrorMessage = "شناسه کاربر نامعتبر است")]
    public int UserId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "شناسه محصول نامعتبر است")]
    public int ProductId { get; set; }

    [Range(1, 1000, ErrorMessage = "تعداد باید بین ۱ تا ۱۰۰۰ باشد")]
    public int Quantity { get; set; }
}

/// <summary>
/// ورودی ویرایش تعداد یک سفارش
/// </summary>
public class OrderUpdateInput
{
    [Range(1, 1000, ErrorMessage = "تعداد باید بین ۱ تا ۱۰۰۰ باشد")]
    public int Quantity { get; set; }
}
