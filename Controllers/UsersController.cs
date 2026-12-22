using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Data;
using ShopFlow.Dtos;
using ShopFlow.Models;
using ShopFlow.Services;

namespace ShopFlow.Controllers;

/// <summary>
/// مدیریت کاربران، ثبت‌نام، ورود و نقش‌ها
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
    public async Task<IActionResult> GetAll([FromQuery] UserRole? role = null)
    {
        var query = _db.Users.AsNoTracking().AsQueryable();

        if (role.HasValue)
            query = query.Where(u => u.Role == role.Value);

        var users = await query.OrderBy(u => u.Id).ToListAsync();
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
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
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

    /// <summary>
    /// دریافت اطلاعات کاربر وارد‌شده (نیازمند توکن)
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> GetProfile()
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
            return NotFound(new { message = "کاربر پیدا نشد", status = 404 });

        return Ok(UserResponse.FromUser(user));
    }

    /// <summary>
    /// ویرایش نام کاربر وارد‌شده (نیازمند توکن)
    /// </summary>
    [Authorize]
    [HttpPut("me")]
    public async Task<IActionResult> UpdateProfile(UserUpdateInput input)
    {
        var user = await GetCurrentUserAsync();
        if (user is null)
            return NotFound(new { message = "کاربر پیدا نشد", status = 404 });

        user.FullName = input.FullName.Trim();
        await _db.SaveChangesAsync();

        return Ok(UserResponse.FromUser(user));
    }

    /// <summary>
    /// پنل مدیریت (فقط کاربران با نقش Admin)
    /// </summary>
    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpGet("admin-panel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> AdminPanel()
    {
        var paidOrders = await _db.Orders
            .Where(o => o.Status == OrderStatus.Paid)
            .Select(o => o.TotalPrice)
            .ToListAsync();

        return Ok(new
        {
            message = "به پنل مدیریت خوش آمدید",
            totalUsers = await _db.Users.CountAsync(),
            totalProducts = await _db.Products.CountAsync(),
            totalOrders = await _db.Orders.CountAsync(),
            totalSales = paidOrders.Sum()
        });
    }

    /// <summary>
    /// حذف کاربر (فقط مدیر)
    /// </summary>
    [Authorize(Roles = nameof(UserRole.Admin))]
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null)
            return NotFound(new { message = "کاربر پیدا نشد", status = 404 });

        var currentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (currentId == id.ToString())
            return BadRequest(new { message = "نمی‌توانید حساب کاربری خودتان را حذف کنید", status = 400 });

        if (await _db.Orders.AnyAsync(o => o.UserId == id))
            return Conflict(new { message = "این کاربر سفارش ثبت‌شده دارد و قابل حذف نیست", status = 409 });

        _db.Users.Remove(user);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    private Task<User?> GetCurrentUserAsync()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idValue, out var id))
            return Task.FromResult<User?>(null);

        return _db.Users.FirstOrDefaultAsync(u => u.Id == id);
    }
}
