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
    /// دریافت لیست محصولات
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var products = await _db.Products.AsNoTracking().OrderBy(p => p.Id).ToListAsync();
        return Ok(products);
    }

    /// <summary>
    /// دریافت یک محصول با شناسه
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return NotFound(new { message = "محصول پیدا نشد", status = 404 });

        return Ok(product);
    }

    /// <summary>
    /// افزودن محصول جدید
    /// </summary>
    [HttpPost]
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
    /// حذف محصول
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return NotFound(new { message = "محصول پیدا نشد", status = 404 });

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
