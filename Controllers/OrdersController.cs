using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopFlow.Data;
using ShopFlow.Dtos;
using ShopFlow.Models;

namespace ShopFlow.Controllers;

/// <summary>
/// مدیریت سفارش‌ها و چرخه وضعیت آن‌ها
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;

    private static readonly Dictionary<OrderStatus, OrderStatus[]> AllowedTransitions = new()
    {
        [OrderStatus.Pending] = new[] { OrderStatus.Paid, OrderStatus.Cancelled },
        [OrderStatus.Paid] = new[] { OrderStatus.Shipped, OrderStatus.Cancelled },
        [OrderStatus.Shipped] = new[] { OrderStatus.Delivered },
        [OrderStatus.Delivered] = Array.Empty<OrderStatus>(),
        [OrderStatus.Cancelled] = Array.Empty<OrderStatus>()
    };

    public OrdersController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// لیست سفارش‌ها با صفحه‌بندی و فیلتر وضعیت
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] OrderStatus? status = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (page < 1 || pageSize < 1 || pageSize > 100)
            return BadRequest(new { message = "پارامترهای صفحه‌بندی نامعتبر است (page >= 1 و 1 <= pageSize <= 100)", status = 400 });

        var query = _db.Orders.AsNoTracking().AsQueryable();
        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new PagedResult<Order>
        {
            Total = total,
            Page = page,
            PageSize = pageSize,
            Items = items
        });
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
    /// لیست وضعیت‌های مجاز سفارش
    /// </summary>
    [HttpGet("statuses")]
    public IActionResult GetStatuses()
    {
        var statuses = Enum.GetValues<OrderStatus>()
            .Select(status => new
            {
                value = status.ToString(),
                title = status switch
                {
                    OrderStatus.Pending => "در انتظار پرداخت",
                    OrderStatus.Paid => "پرداخت‌شده",
                    OrderStatus.Shipped => "ارسال‌شده",
                    OrderStatus.Delivered => "تحویل‌شده",
                    OrderStatus.Cancelled => "لغوشده",
                    _ => status.ToString()
                }
            });

        return Ok(statuses);
    }

    /// <summary>
    /// ثبت سفارش جدید با بررسی موجودی انبار
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(Order), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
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

    /// <summary>
    /// ویرایش تعداد سفارش در انتظار پرداخت
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, OrderUpdateInput input)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (order is null)
            return NotFound(new { message = "سفارش پیدا نشد", status = 404 });

        if (order.Status != OrderStatus.Pending)
            return Conflict(new { message = "فقط سفارش‌های در انتظار پرداخت قابل ویرایش هستند", status = 409 });

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == order.ProductId);
        if (product is null)
            return NotFound(new { message = "محصول پیدا نشد", status = 404 });

        var difference = input.Quantity - order.Quantity;
        if (difference > 0 && product.Stock < difference)
            return Conflict(new
            {
                message = "موجودی انبار برای افزایش تعداد کافی نیست",
                status = 409,
                available = product.Stock
            });

        product.Stock -= difference;
        order.Quantity = input.Quantity;
        order.TotalPrice = product.Price * input.Quantity;

        await _db.SaveChangesAsync();
        return Ok(order);
    }

    /// <summary>
    /// تغییر وضعیت سفارش با رعایت چرخه مجاز
    /// </summary>
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> ChangeStatus(int id, [FromQuery] string status)
    {
        if (!Enum.TryParse<OrderStatus>(status, true, out var newStatus) || !Enum.IsDefined(newStatus))
            return BadRequest(new
            {
                message = $"وضعیت نامعتبر است. مقادیر مجاز: {string.Join("، ", Enum.GetNames<OrderStatus>())}",
                status = 400
            });

        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (order is null)
            return NotFound(new { message = "سفارش پیدا نشد", status = 404 });

        if (order.Status == newStatus)
            return Ok(order);

        if (!AllowedTransitions[order.Status].Contains(newStatus))
            return Conflict(new
            {
                message = $"تغییر وضعیت از {order.Status} به {newStatus} مجاز نیست",
                status = 409,
                allowed = AllowedTransitions[order.Status].Select(s => s.ToString())
            });

        if (newStatus == OrderStatus.Cancelled)
        {
            var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == order.ProductId);
            if (product is not null)
                product.Stock += order.Quantity;
        }

        order.Status = newStatus;
        await _db.SaveChangesAsync();

        return Ok(order);
    }

    /// <summary>
    /// دریافت رسید خلاصه یک سفارش
    /// </summary>
    [HttpGet("{id:int}/receipt")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetReceipt(int id)
    {
        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        if (order is null)
            return NotFound(new { message = "سفارش پیدا نشد", status = 404 });

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == order.UserId);
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == order.ProductId);

        return Ok(new
        {
            receiptNumber = $"SF-{order.Id:000000}",
            issuedAt = DateTime.Now,
            orderId = order.Id,
            status = order.Status,
            createdAt = order.CreatedAt,
            customer = user is null ? null : new { user.Id, user.FullName, user.Email },
            product = product is null ? null : new { product.Id, product.Name, product.Category },
            quantity = order.Quantity,
            unitPrice = product?.Price,
            totalPrice = order.TotalPrice
        });
    }

    /// <summary>
    /// حذف سفارش و بازگرداندن موجودی انبار
    /// </summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id);
        if (order is null)
            return NotFound(new { message = "سفارش پیدا نشد", status = 404 });

        if (order.Status != OrderStatus.Cancelled)
        {
            var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == order.ProductId);
            if (product is not null)
                product.Stock += order.Quantity;
        }

        _db.Orders.Remove(order);
        await _db.SaveChangesAsync();

        return NoContent();
    }
}
