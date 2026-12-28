using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Data;

namespace ShopFlow.Controllers;

/// <summary>
/// سرویس‌های سیستمی: سلامت، آمار، زمان سرور و نمونه خطاهای HTTP
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class SystemController : ControllerBase
{
    private readonly AppDbContext _db;

    public SystemController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// بررسی سلامت سرویس و اتصال پایگاه داده
    /// </summary>
    [HttpGet("health")]
    public async Task<IActionResult> Health()
    {
        var canConnect = await _db.Database.CanConnectAsync();

        return Ok(new
        {
            status = canConnect ? "Healthy" : "Degraded",
            database = canConnect ? "Connected" : "Disconnected",
            time = DateTime.Now
        });
    }

    /// <summary>
    /// آمار کلی فروشگاه
    /// </summary>
    [HttpGet("stats")]
    public async Task<IActionResult> Stats()
    {
        var paidTotals = await _db.Orders
            .Where(o => o.Status == Models.OrderStatus.Paid)
            .Select(o => o.TotalPrice)
            .ToListAsync();

        return Ok(new
        {
            products = await _db.Products.CountAsync(),
            users = await _db.Users.CountAsync(),
            orders = await _db.Orders.CountAsync(),
            pendingOrders = await _db.Orders.CountAsync(o => o.Status == Models.OrderStatus.Pending),
            lowStockProducts = await _db.Products.CountAsync(p => p.Stock <= 3),
            totalSales = paidTotals.Sum(),
            generatedAt = DateTime.Now
        });
    }

    /// <summary>
    /// ساعت جاری سرور
    /// </summary>
    [HttpGet("time")]
    public IActionResult Time()
    {
        return Ok(new { serverTime = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss") });
    }

    /// <summary>
    /// نمایش لیست Enumهای کاربری سیستم
    /// </summary>
    [HttpGet("enums")]
    public IActionResult Enums()
    {
        return Ok(new
        {
            userRoles = Enum.GetNames<Models.UserRole>(),
            orderStatuses = Enum.GetNames<Models.OrderStatus>()
        });
    }

    /// <summary>
    /// شبیه‌سازی کدهای خطای رایج HTTP
    /// </summary>
    /// <param name="code">کد وضعیت موردنظر مانند 400، 401، 403، 404، 409، 429، 500</param>
    [HttpGet("error/{code:int}")]
    public IActionResult ErrorDemo(int code)
    {
        return code switch
        {
            400 => BadRequest(new { message = "درخواست نامعتبر است (Bad Request)", status = 400 }),
            401 => Unauthorized(new { message = "احراز هویت انجام نشده است (Unauthorized)", status = 401 }),
            403 => StatusCode(403, new { message = "شما به این بخش دسترسی ندارید (Forbidden)", status = 403 }),
            404 => NotFound(new { message = "منبع مورد نظر پیدا نشد (Not Found)", status = 404 }),
            405 => StatusCode(405, new { message = "متد HTTP مجاز نیست (Method Not Allowed)", status = 405 }),
            409 => Conflict(new { message = "تداخل با وضعیت فعلی داده (Conflict)", status = 409 }),
            415 => StatusCode(415, new { message = "نوع محتوای درخواست پشتیبانی نمی‌شود (Unsupported Media Type)", status = 415 }),
            422 => UnprocessableEntity(new { message = "داده معتبر است اما قابل پردازش نیست (Unprocessable Entity)", status = 422 }),
            429 => StatusCode(429, new { message = "تعداد درخواست‌ها بیش از حد مجاز است (Too Many Requests)", status = 429 }),
            500 => StatusCode(500, new { message = "خطای پیش‌بینی‌نشده در سرور (Internal Server Error)", status = 500 }),
            502 => StatusCode(502, new { message = "پاسخ نامعتبر از سرویس بیرونی (Bad Gateway)", status = 502 }),
            _ => BadRequest(new
            {
                message = "کد خطای پشتیبانی‌شده: 400، 401، 403، 404، 405، 409، 415، 422، 429، 500، 502",
                status = 400
            })
        };
    }

    /// <summary>
    /// تست محدودیت نرخ درخواست (۳ درخواست در هر ۱۰ ثانیه)
    /// </summary>
    [HttpGet("rate-limited")]
    [EnableRateLimiting("demo")]
    public IActionResult RateLimited()
    {
        return Ok(new { message = "درخواست در محدوده مجاز انجام شد", time = DateTime.Now });
    }
}
