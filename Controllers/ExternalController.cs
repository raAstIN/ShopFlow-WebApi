using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;

namespace ShopFlow.Controllers;

/// <summary>
/// اتصال به سرویس‌های بیرونی (نرخ ارز و فهرست ارزها)
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ExternalController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<ExternalController> _logger;

    public ExternalController(IHttpClientFactory httpClientFactory, ILogger<ExternalController> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    /// <summary>
    /// دریافت نرخ تبدیل ارز از سرویس Frankfurter
    /// </summary>
    /// <param name="from">ارز مبدأ مانند USD</param>
    /// <param name="to">ارز مقصد مانند EUR</param>
    [HttpGet("exchange-rate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetExchangeRate([FromQuery] string from = "USD", [FromQuery] string to = "EUR")
    {
        if (!Regex.IsMatch(from, "^[A-Za-z]{3}$") || !Regex.IsMatch(to, "^[A-Za-z]{3}$"))
            return BadRequest(new { message = "کد ارز باید سه حرف انگلیسی باشد (مانند USD یا EUR)", status = 400 });

        from = from.ToUpperInvariant();
        to = to.ToUpperInvariant();

        if (from == to)
            return BadRequest(new { message = "ارز مبدأ و مقصد نباید یکسان باشند", status = 400 });

        try
        {
            var client = _httpClientFactory.CreateClient("frankfurter");
            var response = await client.GetAsync($"latest?base={from}&symbols={to}");

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Frankfurter API returned {StatusCode} for {From}->{To}",
                    response.StatusCode, from, to);
                return StatusCode(502, new { message = "سرویس بیرونی پاسخ معتبری برنگرداند", status = 502 });
            }

            await using var stream = await response.Content.ReadAsStreamAsync();
            using var document = await JsonDocument.ParseAsync(stream);

            var rates = document.RootElement.GetProperty("rates");
            if (!rates.TryGetProperty(to, out var rateElement))
                return StatusCode(502, new { message = "نرخ ارز موردنظر در پاسخ سرویس بیرونی وجود ندارد", status = 502 });

            var date = document.RootElement.TryGetProperty("date", out var dateElement)
                ? dateElement.GetString()
                : null;

            return Ok(new
            {
                @base = from,
                target = to,
                rate = rateElement.GetDecimal(),
                date,
                source = "Frankfurter API"
            });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Failed to call Frankfurter API for {From}->{To}", from, to);
            return StatusCode(502, new { message = "ارتباط با سرویس بیرونی برقرار نشد", status = 502 });
        }
    }

    /// <summary>
    /// دریافت فهرست ارزهای پشتیبانی‌شده
    /// </summary>
    [HttpGet("currencies")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetCurrencies()
    {
        try
        {
            var client = _httpClientFactory.CreateClient("frankfurter");
            var response = await client.GetAsync("currencies");

            if (!response.IsSuccessStatusCode)
                return StatusCode(502, new { message = "سرویس بیرونی پاسخ معتبری برنگرداند", status = 502 });

            await using var stream = await response.Content.ReadAsStreamAsync();
            using var document = await JsonDocument.ParseAsync(stream);

            var currencies = new Dictionary<string, string>();
            foreach (var property in document.RootElement.EnumerateObject())
                currencies[property.Name] = property.Value.GetString() ?? string.Empty;

            return Ok(new
            {
                count = currencies.Count,
                currencies,
                source = "Frankfurter API"
            });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Failed to call Frankfurter API for currencies");
            return StatusCode(502, new { message = "ارتباط با سرویس بیرونی برقرار نشد", status = 502 });
        }
    }
}
