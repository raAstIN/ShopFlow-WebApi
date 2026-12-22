using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Data;
using ShopFlow.Dtos;
using ShopFlow.Models;
using ShopFlow.Services;

namespace ShopFlow.Controllers;

/// <summary>
/// مدیریت کاربران، ثبت‌نام و ورود
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TokenService _tokenService;
    private readonly IPasswordHasher<User> _passwordHasher;

    public UsersController(AppDbContext db, TokenService tokenService, IPasswordHasher<User> passwordHasher)
    {
        _db = db;
        _tokenService = tokenService;
        _passwordHasher = passwordHasher;
    }

    /// <summary>
    /// دریافت لیست کاربران (بدون اطلاعات حساس)
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await _db.Users.AsNoTracking().OrderBy(u => u.Id).ToListAsync();
        return Ok(users.Select(UserResponse.FromUser));
    }

    /// <summary>
    /// دریافت یک کاربر با شناسه
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
            return NotFound(new { message = "کاربر پیدا نشد", status = 404 });

        return Ok(UserResponse.FromUser(user));
    }

    /// <summary>
    /// ثبت‌نام کاربر جدید با نقش مشتری
    /// </summary>
    [HttpPost("register")]
    public async Task<IActionResult> Register(UserRegisterInput input)
    {
        var email = input.Email.Trim().ToLowerInvariant();

        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict(new { message = "این ایمیل قبلاً ثبت شده است", status = 409 });

        var user = new User
        {
            FullName = input.FullName.Trim(),
            Email = email,
            Role = UserRole.Customer
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, input.Password);

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = user.Id }, UserResponse.FromUser(user));
    }

    /// <summary>
    /// ورود کاربر و دریافت توکن JWT
    /// </summary>
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginInput input)
    {
        var email = input.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null)
            return Unauthorized(new { message = "ایمیل یا رمز عبور اشتباه است", status = 401 });

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, input.Password);
        if (verification == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "ایمیل یا رمز عبور اشتباه است", status = 401 });

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = _passwordHasher.HashPassword(user, input.Password);
            await _db.SaveChangesAsync();
        }

        var token = _tokenService.CreateToken(user);

        return Ok(new
        {
            message = "ورود موفق",
            token,
            tokenType = "Bearer",
            expiresInMinutes = _tokenService.ExpiresMinutes,
            user = UserResponse.FromUser(user)
        });
    }
}
