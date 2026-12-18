using System.ComponentModel.DataAnnotations;

namespace ShopFlow.Dtos;

/// <summary>
/// ورودی ساخت یا ویرایش محصول
/// </summary>
public class ProductInput
{
    [Required(ErrorMessage = "نام محصول الزامی است")]
    [StringLength(120, MinimumLength = 2, ErrorMessage = "نام محصول باید بین ۲ تا ۱۲۰ کاراکتر باشد")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "دسته‌بندی الزامی است")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "دسته‌بندی باید بین ۲ تا ۶۰ کاراکتر باشد")]
    public string Category { get; set; } = string.Empty;

    [Range(0, 1_000_000_000, ErrorMessage = "قیمت باید بین ۰ تا ۱٬۰۰۰٬۰۰۰٬۰۰۰ باشد")]
    public decimal Price { get; set; }

    [Range(0, 100_000, ErrorMessage = "موجودی باید بین ۰ تا ۱۰۰٬۰۰۰ باشد")]
    public int Stock { get; set; }
}
