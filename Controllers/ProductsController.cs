using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Data;
using ShopFlow.Dtos;
using ShopFlow.Models;

namespace ShopFlow.Controllers;

/// <summary>
/// مدیریت محصولات فروشگاه
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProductsController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// دریافت لیست محصولات با صفحه‌بندی، فیلتر و مرتب‌سازی
    /// </summary>
    /// <param name="page">شماره صفحه (از ۱ شروع می‌شود)</param>
    /// <param name="pageSize">تعداد آیتم در هر صفحه (۱ تا ۱۰۰)</param>
    /// <param name="category">فیلتر بر اساس دسته‌بندی</param>
    /// <param name="search">جست‌وجو در نام محصول</param>
    /// <param name="sort">مرتب‌سازی: price، price_desc، name، stock</param>
    [HttpGet]
    public async Task<ActionResult<PagedResult<Product>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? category = null,
        [FromQuery] string? search = null,
        [FromQuery] string? sort = null)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
            return BadRequest(new { message = "پارامترهای صفحه‌بندی نامعتبر است (page >= 1 و 1 <= pageSize <= 100)", status = 400 });

        var query = _db.Products.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search));

        query = sort?.ToLowerInvariant() switch
        {
            "price" => query.OrderBy(p => p.Price),
            "price_desc" => query.OrderByDescending(p => p.Price),
            "name" => query.OrderBy(p => p.Name),
            "stock" => query.OrderBy(p => p.Stock),
            _ => query.OrderBy(p => p.Id)
        };

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new PagedResult<Product>
        {
            Total = total,
            Page = page,
            PageSize = pageSize,
            Items = items
        });
    }

    /// <summary>
    /// دریافت یک محصول با شناسه
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Product), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return NotFound(new { message = "محصول پیدا نشد", status = 404 });

        return Ok(product);
    }

    /// <summary>
    /// جست‌وجوی محصولات بر اساس نام
    /// </summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string name, [FromQuery] int limit = 20)
    {
        if (string.IsNullOrWhiteSpace(name))
            return BadRequest(new { message = "پارامتر name الزامی است", status = 400 });

        if (limit < 1 || limit > 100)
            return BadRequest(new { message = "پارامتر limit باید بین ۱ تا ۱۰۰ باشد", status = 400 });

        var result = await _db.Products.AsNoTracking()
            .Where(p => p.Name.Contains(name))
            .OrderBy(p => p.Id)
            .Take(limit)
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>
    /// فیلتر محصولات بر اساس دسته‌بندی
    /// </summary>
    [HttpGet("category/{category}")]
    public async Task<IActionResult> GetByCategory(string category)
    {
        var result = await _db.Products.AsNoTracking()
            .Where(p => p.Category == category)
            .ToListAsync();

        if (result.Count == 0)
            return NotFound(new { message = "محصولی در این دسته‌بندی نیست", status = 404 });

        return Ok(result);
    }

    /// <summary>
    /// دریافت فقط محصولات موجود در انبار
    /// </summary>
    [HttpGet("available")]
    public async Task<IActionResult> GetAvailable()
    {
        var result = await _db.Products.AsNoTracking()
            .Where(p => p.Stock > 0)
            .ToListAsync();

        return Ok(result);
    }

    /// <summary>
    /// تعداد کل محصولات
    /// </summary>
    [HttpGet("count")]
    public async Task<IActionResult> Count()
    {
        var count = await _db.Products.CountAsync();
        return Ok(new { count });
    }

    /// <summary>
    /// افزودن محصول جدید
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Product), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(ProductInput input)
    {
        var name = input.Name.Trim();

        if (await _db.Products.AnyAsync(p => p.Name == name))
            return Conflict(new { message = "محصولی با این نام قبلاً ثبت شده است", status = 409 });

        var product = new Product
        {
            Name = name,
            Category = input.Category.Trim(),
            Price = input.Price,
            Stock = input.Stock
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, product);
    }

    /// <summary>
    /// ویرایش کامل محصول
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductInput input)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return NotFound(new { message = "محصول پیدا نشد", status = 404 });

        var name = input.Name.Trim();
        if (await _db.Products.AnyAsync(p => p.Id != id && p.Name == name))
            return Conflict(new { message = "محصولی با این نام قبلاً ثبت شده است", status = 409 });

        product.Name = name;
        product.Category = input.Category.Trim();
        product.Price = input.Price;
        product.Stock = input.Stock;

        await _db.SaveChangesAsync();
        return Ok(product);
    }

    /// <summary>
    /// اعمال تخفیف درصدی روی قیمت محصول
    /// </summary>
    [HttpPatch("{id:int}/discount")]
    public async Task<IActionResult> ApplyDiscount(int id, [FromQuery] int percent)
    {
        if (percent < 1 || percent > 90)
            return BadRequest(new { message = "درصد تخفیف باید بین ۱ تا ۹۰ باشد", status = 400 });

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return NotFound(new { message = "محصول پیدا نشد", status = 404 });

        product.Price = Math.Round(product.Price * (100 - percent) / 100m, 0);
        await _db.SaveChangesAsync();

        return Ok(product);
    }

    /// <summary>
    /// افزایش موجودی انبار محصول
    /// </summary>
    [HttpPatch("{id:int}/restock")]
    public async Task<IActionResult> Restock(int id, [FromQuery] int amount)
    {
        if (amount < 1 || amount > 100_000)
            return BadRequest(new { message = "مقدار افزایش موجودی باید بین ۱ تا ۱۰۰٬۰۰۰ باشد", status = 400 });

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return NotFound(new { message = "محصول پیدا نشد", status = 404 });

        product.Stock += amount;
        await _db.SaveChangesAsync();

        return Ok(product);
    }

    /// <summary>
    /// حذف محصول (در صورت نداشتن سفارش)
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return NotFound(new { message = "محصول پیدا نشد", status = 404 });

        if (await _db.Orders.AnyAsync(o => o.ProductId == id))
            return Conflict(new { message = "این محصول در سفارش‌ها استفاده شده و قابل حذف نیست", status = 409 });

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
