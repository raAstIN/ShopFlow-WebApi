using System.ComponentModel.DataAnnotations;
using ShopFlow.Models;

namespace ShopFlow.Dtos;

/// <summary>
/// ورودی ثبت‌نام کاربر جدید
/// </summary>
public class UserRegisterInput
{
    [Required(ErrorMessage = "نام کامل الزامی است")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "نام کامل باید بین ۳ تا ۸۰ کاراکتر باشد")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "ایمیل الزامی است")]
    [EmailAddress(ErrorMessage = "قالب ایمیل نامعتبر است")]
    [StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "رمز عبور الزامی است")]
    [StringLength(64, MinimumLength = 4, ErrorMessage = "رمز عبور باید بین ۴ تا ۶۴ کاراکتر باشد")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// ورودی ورود به حساب کاربری
/// </summary>
public class LoginInput
{
    [Required(ErrorMessage = "ایمیل الزامی است")]
    [EmailAddress(ErrorMessage = "قالب ایمیل نامعتبر است")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "رمز عبور الزامی است")]
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// ورودی ویرایش نام کاربر
/// </summary>
public class UserUpdateInput
{
    [Required(ErrorMessage = "نام کامل الزامی است")]
    [StringLength(80, MinimumLength = 3, ErrorMessage = "نام کامل باید بین ۳ تا ۸۰ کاراکتر باشد")]
    public string FullName { get; set; } = string.Empty;
}

/// <summary>
/// خروجی امن کاربر (بدون رمز عبور)
/// </summary>
public class UserResponse
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateTime CreatedAt { get; set; }

    public static UserResponse FromUser(User user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        Role = user.Role,
        CreatedAt = user.CreatedAt
    };
}
