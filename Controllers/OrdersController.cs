using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Data;
using ShopFlow.Dtos;
using ShopFlow.Models;

namespace ShopFlow.Controllers;

/// <summary>
/// مدیریت سفارش‌ها
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;

    public OrdersController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// لیست سفارش‌ها
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var orders = await _db.Orders.AsNoTracking().OrderByDescending(o => o.Id).ToListAsync();
        return Ok(orders);
    }

    /// <summary>
    /// دریافت یک سفارش با شناسه
    /// </summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        if (order is null)
            return NotFound(new { message = "سفارش پیدا نشد", status = 404 });

        return Ok(order);
    }

    /// <summary>
    /// دریافت سفارش‌های یک کاربر
    /// </summary>
    [HttpGet("user/{userId:int}")]
    public async Task<IActionResult> GetByUser(int userId)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId))
            return NotFound(new { message = "کاربر پیدا نشد", status = 404 });

        var orders = await _db.Orders.AsNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.Id)
            .ToListAsync();

        return Ok(orders);
    }

    /// <summary>
    /// ثبت سفارش جدید با بررسی موجودی انبار
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create(OrderInput input)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == input.UserId))
            return NotFound(new { message = "کاربر پیدا نشد", status = 404 });

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == input.ProductId);
        if (product is null)
            return NotFound(new { message = "محصول پیدا نشد", status = 404 });

        if (product.Stock < input.Quantity)
            return Conflict(new
            {
                message = "موجودی انبار کافی نیست",
                status = 409,
                available = product.Stock
            });

        product.Stock -= input.Quantity;

        var order = new Order
        {
            UserId = input.UserId,
            ProductId = input.ProductId,
            Quantity = input.Quantity,
            TotalPrice = product.Price * input.Quantity,
            Status = OrderStatus.Pending
        };

        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }
}
