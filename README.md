# ShopFlow Web API

REST API فروشگاه آنلاین **ShopFlow** برای مدیریت محصولات، کاربران، سفارش‌ها و گزارش‌های فروشگاه؛ ساخته‌شده با **ASP.NET Core (.NET 10)**، **Entity Framework Core** و **SQLite**.

<div align="right">

| | |
|---|---|
| **نسخه** | `1.0.0` |
| **فرمت پاسخ‌ها** | JSON (UTF-8) |
| **مستندات تعاملی** | `/swagger` |
| **پورت پیش‌فرض** | `http://localhost:5080` |

</div>

---

## قابلیت‌ها

- **مدیریت محصولات**: CRUD کامل، صفحه‌بندی، مرتب‌سازی، فیلتر دسته‌بندی، جست‌وجو، تخفیف درصدی، افزایش موجودی
- **مدیریت کاربران**: ثبت‌نام، ورود با JWT، پروفایل کاربر، پنل مدیریت مبتنی بر نقش
- **مدیریت سفارش‌ها**: ثبت سفارش با بررسی موجودی، ویرایش تعداد، چرخه وضعیت با `enum`، بازگرداندن خودکار موجودی هنگام لغو یا حذف
- **احراز هویت و مجوزدهی**: JWT Bearer و نقش‌های `Admin` / `Customer`
- **اعتبارسنجی ورودی**: DTO + DataAnnotations با پاسخ 400 ساخت‌یافته و فارسی
- **پایگاه داده واقعی**: EF Core + SQLite + Migrations + داده‌های اولیه
- **مدیریت خطا**: Middleware سراسری برای 500، پاسخ JSON یکپارچه برای 401/403/429 و نمونه‌سازی کدهای خطای HTTP
- **Rate Limiting**: محدودیت ۳ درخواست در ۱۰ ثانیه روی `/api/system/rate-limited`
- **سرویس بیرونی**: دریافت نرخ ارز و فهرست ارزها از Frankfurter API با `HttpClient`
- **مستندات**: Swagger/OpenAPI با توضیحات XML، مدل امنیتی Bearer و مجموعه درخواست آماده در `ShopFlow.http`

---

## پشته فناوری

- .NET 10 / ASP.NET Core Web API (Controller-based)
- Entity Framework Core 10 + SQLite
- JWT Bearer Authentication (`Microsoft.AspNetCore.Authentication.JwtBearer`)
- Swagger / OpenAPI (`Swashbuckle.AspNetCore`)
- Rate Limiting داخلی ASP.NET Core
- `IHttpClientFactory` برای ارتباط با سرویس بیرونی

---

## ساختار پروژه

```text
ShopFlow/
├── Controllers/
│   ├── ProductsController.cs      # مدیریت محصولات
│   ├── UsersController.cs         # ثبت‌نام، ورود، پروفایل و پنل مدیریت
│   ├── OrdersController.cs        # سفارش‌ها و چرخه وضعیت
│   ├── SystemController.cs        # سلامت، آمار، Enumها و نمونه خطاها
│   └── ExternalController.cs      # نرخ ارز و ارزها از سرویس بیرونی
├── Data/
│   ├── AppDbContext.cs            # DbContext و تنظیمات EF Core
│   └── DbInitializer.cs           # اعمال Migration و درج داده‌های نمونه
├── Dtos/                          # مدل‌های ورودی/خروجی و اعتبارسنجی
│   ├── ProductDtos.cs
│   ├── UserDtos.cs
│   ├── OrderDtos.cs
│   └── PagedResult.cs
├── Middleware/
│   └── ExceptionHandlingMiddleware.cs
├── Migrations/                    # Migrationهای EF Core
├── Models/
│   ├── Enums.cs                   # UserRole و OrderStatus
│   ├── Product.cs
│   ├── User.cs
│   └── Order.cs
├── Services/
│   └── TokenService.cs            # ساخت توکن JWT
├── Properties/launchSettings.json
├── appsettings.json
├── Program.cs
├── ShopFlow.http                  # درخواست‌های آماده تست
├── ShopFlow.sln
├── dotnet-tools.json              # ابزار dotnet-ef
└── README.md
```

---

## اجرا

### پیش‌نیازها

- .NET SDK 10

### مراحل

```bash
git clone https://github.com/raAstIN/ShopFlow-WebApi.git
cd ShopFlow-WebApi

dotnet tool restore
dotnet restore
dotnet run
```

در اولین اجرا، پایگاه داده `shopflow.db` ساخته می‌شود، Migrationها اعمال می‌شوند و داده‌های نمونه درج می‌شوند.

سپس آدرس‌های زیر در دسترس هستند:

- API: `http://localhost:5080`
- Swagger UI: `http://localhost:5080/swagger`
- OpenAPI JSON: `http://localhost:5080/swagger/v1/swagger.json`

### حساب‌های نمونه

| نقش | ایمیل | رمز عبور |
|---|---|---|
| مدیر | `admin@shopflow.local` | `Admin@1234` |
| مشتری | `user@shopflow.local` | `User@1234` |

### نحوه استفاده از توکن

```bash
curl -X POST http://localhost:5080/api/users/login \
  -H "Content-Type: application/json" \
  -d '{"email":"admin@shopflow.local","password":"Admin@1234"}'
```

مقدار `token` را در هدر زیر قرار دهید:

```text
Authorization: Bearer <token>
```

در Swagger UI روی دکمه **Authorize** بزنید و توکن را وارد کنید.

---

## APIها

### Products — `/api/products`

| متد | مسیر | توضیح | وضعیت‌ها |
|---|---|---|---|
| GET | `/api/products` | لیست با `page`، `pageSize`، `category`، `search`، `sort` | 200، 400 |
| GET | `/api/products/{id}` | یک محصول | 200، 404 |
| GET | `/api/products/search?name=` | جست‌وجو در نام با `limit` | 200، 400 |
| GET | `/api/products/category/{category}` | فیلتر دسته‌بندی | 200، 404 |
| GET | `/api/products/available` | محصولات موجود | 200 |
| GET | `/api/products/count` | تعداد محصولات | 200 |
| POST | `/api/products` | افزودن محصول | 201، 400، 409 |
| PUT | `/api/products/{id}` | ویرایش کامل | 200، 400، 404، 409 |
| PATCH | `/api/products/{id}/discount?percent=` | تخفیف ۱ تا ۹۰ درصد | 200، 400، 404 |
| PATCH | `/api/products/{id}/restock?amount=` | افزایش موجودی | 200، 400، 404 |
| DELETE | `/api/products/{id}` | حذف محصول | 204، 404، 409 |

### Users — `/api/users`

| متد | مسیر | احراز هویت | توضیح | وضعیت‌ها |
|---|---|---|---|---|
| GET | `/api/users` | عمومی | لیست کاربران (`role` اختیاری) | 200 |
| GET | `/api/users/{id}` | عمومی | یک کاربر | 200، 404 |
| POST | `/api/users/register` | عمومی | ثبت‌نام | 201، 400، 409 |
| POST | `/api/users/login` | عمومی | ورود و دریافت JWT | 200، 400، 401 |
| GET | `/api/users/me` | Bearer | پروفایل کاربر جاری | 200، 401 |
| PUT | `/api/users/me` | Bearer | ویرایش نام کاربر | 200، 400، 401 |
| GET | `/api/users/admin-panel` | Admin | خلاصه پنل مدیریت | 200، 401، 403 |
| DELETE | `/api/users/{id}` | Admin | حذف کاربر | 204، 400، 401، 403، 404، 409 |

### Orders — `/api/orders`

| متد | مسیر | توضیح | وضعیت‌ها |
|---|---|---|---|
| GET | `/api/orders` | لیست با `status`، `page`، `pageSize` | 200، 400 |
| GET | `/api/orders/{id}` | یک سفارش | 200، 404 |
| GET | `/api/orders/user/{userId}` | سفارش‌های کاربر | 200، 404 |
| GET | `/api/orders/statuses` | Enum وضعیت‌ها با عنوان فارسی | 200 |
| POST | `/api/orders` | ثبت سفارش و کاهش موجودی | 201، 400، 404، 409 |
| PUT | `/api/orders/{id}` | ویرایش تعداد سفارش Pending | 200، 400، 404، 409 |
| PATCH | `/api/orders/{id}/status?status=` | تغییر وضعیت طبق چرخه مجاز | 200، 400، 404، 409 |
| GET | `/api/orders/{id}/receipt` | رسید خلاصه سفارش | 200، 404 |
| DELETE | `/api/orders/{id}` | حذف سفارش و بازگشت موجودی | 204، 404 |

### System — `/api/system`

| متد | مسیر | توضیح |
|---|---|---|
| GET | `/api/system/health` | سلامت سرویس و اتصال دیتابیس |
| GET | `/api/system/stats` | آمار محصولات، کاربران، سفارش‌ها و فروش |
| GET | `/api/system/time` | زمان سرور |
| GET | `/api/system/enums` | مقادیر `UserRole` و `OrderStatus` |
| GET | `/api/system/error/{code}` | نمونه پاسخ برای کد خطای موردنظر |
| GET | `/api/system/rate-limited` | تست Rate Limit (۳ درخواست در ۱۰ ثانیه) |

### External — `/api/external`

| متد | مسیر | توضیح | وضعیت‌ها |
|---|---|---|---|
| GET | `/api/external/exchange-rate?from=USD&to=EUR` | نرخ تبدیل ارز از Frankfurter | 200، 400، 502 |
| GET | `/api/external/currencies` | فهرست ارزهای پشتیبانی‌شده | 200، 502 |

---

## Enumها

### UserRole

| مقدار | توضیح |
|---|---|
| `Customer` | کاربر عادی فروشگاه |
| `Admin` | دسترسی مدیریتی |

### OrderStatus

| مقدار | عنوان | توضیح |
|---|---|---|
| `Pending` | در انتظار پرداخت | وضعیت اولیه سفارش |
| `Paid` | پرداخت‌شده | پرداخت تأیید شده |
| `Shipped` | ارسال‌شده | تحویل به پست/پیک |
| `Delivered` | تحویل‌شده | پایان موفق سفارش |
| `Cancelled` | لغوشده | موجودی به انبار برگشت داده می‌شود |

در پاسخ‌های JSON، Enumها به‌صورت **رشته** سریالایز می‌شوند (مثلاً `"status": "Paid"`).

### چرخه مجاز وضعیت سفارش

```text
Pending ──► Paid ──► Shipped ──► Delivered
   │           │
   └───────────┴──► Cancelled
```

- لغو سفارش در وضعیت `Pending` یا `Paid` مجاز است و موجودی محصول را برمی‌گرداند.
- سفارش `Cancelled` یا `Delivered` دیگر قابل تغییر وضعیت نیست (پاسخ `409`).

---

## کدهای وضعیت HTTP

| کد | معنی | نمونه در پروژه |
|---|---|---|
| 200 | OK | دریافت لیست محصولات |
| 201 | Created | ثبت محصول یا سفارش جدید |
| 204 | No Content | حذف موفق |
| 400 | Bad Request | ورودی نامعتبر، پارامتر اشتباه |
| 401 | Unauthorized | نبود توکن یا رمز اشتباه |
| 403 | Forbidden | دسترسی مشتری به پنل مدیریت |
| 404 | Not Found | محصول، کاربر یا سفارش ناموجود |
| 405 | Method Not Allowed | متد HTTP نامناسب برای مسیر |
| 409 | Conflict | ایمیل تکراری، موجودی ناکافی، وضعیت نامعتبر |
| 415 | Unsupported Media Type | ارسال بدنه غیر JSON |
| 422 | Unprocessable Entity | نمونه در `/api/system/error/422` |
| 429 | Too Many Requests | عبور از محدودیت نرخ درخواست |
| 500 | Internal Server Error | خطای پیش‌بینی‌نشده سرور |
| 502 | Bad Gateway | خطا در ارتباط با سرویس بیرونی |

برای مشاهده نمونه هر خطا:

```bash
curl -i http://localhost:5080/api/system/error/403
curl -i http://localhost:5080/api/system/error/409
curl -i http://localhost:5080/api/system/error/429
```

نمونه پاسخ خطا:

```json
{
  "message": "موجودی انبار کافی نیست",
  "status": 409,
  "available": 0
}
```

نمونه خطای اعتبارسنجی:

```json
{
  "message": "داده‌های ورودی نامعتبر است",
  "status": 400,
  "errors": {
    "Name": ["نام محصول الزامی است"],
    "Price": ["قیمت باید بین ۰ تا ۱٬۰۰۰٬۰۰۰٬۰۰۰ باشد"]
  }
}
```

---

## تست درخواست‌ها

فایل [`ShopFlow.http`](ShopFlow.http) شامل درخواست‌های آماده برای تمام Endpointها است. آن را در Visual Studio یا VS Code (با افزونه REST Client) باز کنید و هر درخواست را اجرا کنید.

پس از ورود، توکن خروجی را در متغیرهای `adminToken` و `customerToken` بالای فایل قرار دهید.

---

## معماری و نکات پیاده‌سازی

- **Controller-based API**: همه کنترلرها از `ControllerBase` ارث می‌برند و مسیرها با `[Route("api/[controller]")]` و ویژگی‌های `[HttpGet]`، `[HttpPost]`، `[HttpPut]`، `[HttpPatch]`، `[HttpDelete]` تعریف شده‌اند.
- **DTO و اعتبارسنجی**: ورودی‌ها با `DataAnnotations` اعتبارسنجی می‌شوند و خطاهای ModelState با `InvalidModelStateResponseFactory` به پاسخ JSON فارسی تبدیل می‌شوند.
- **پایگاه داده**: `AppDbContext` با SQLite؛ قیمت‌ها برای سازگاری با SQLite به `double` تبدیل شده‌اند و Enumها به‌صورت رشته ذخیره می‌شوند. Migration اولیه در پوشه `Migrations` قرار دارد.
- **امنیت**: رمزها با `PasswordHasher` هش می‌شوند؛ مسیرهای محافظت‌شده با `[Authorize]` و `[Authorize(Roles = "Admin")]` مشخص شده‌اند.
- **مدیریت خطا**: `ExceptionHandlingMiddleware` استثناهای پیش‌بینی‌نشده را به پاسخ 500 استاندارد تبدیل می‌کند. پاسخ‌های 401 و 403 و 429 نیز JSON یکپارچه دارند.
- **Rate Limiting**: سیاست `demo` با الگوریتم Fixed Window روی Endpoint `/api/system/rate-limited` فعال است.
- **HttpClient**: کلاینت نام‌دار `frankfurter` با `IHttpClientFactory` ثبت شده و خطاهای شبکه به پاسخ `502` تبدیل می‌شوند.

> **نکته امنیتی**: کلید JWT و حساب‌های نمونه در `appsettings.json` و `DbInitializer.cs` فقط برای اجرای محلی هستند. در محیط واقعی باید کلید از متغیر محیطی یا Secret Manager خوانده شود و رمزها تغییر کنند.

---

## گردش کار Git

توسعه پروژه به‌صورت شاخه‌محور انجام شده است:

| شاخه | توضیح |
|---|---|
| `feature/products-api` | افزودن مدل محصول، CRUD و سپس جست‌وجو، صفحه‌بندی، تخفیف و موجودی |
| `feature/users-api` | ثبت‌نام/ورود با JWT و سپس پروفایل و پنل مدیریت |
| `feature/orders-api` | ثبت سفارش و سپس چرخه وضعیت و بازگشت موجودی |
| `feature/system-api` | سلامت، آمار، زمان، Enumها و نمونه خطاها |
| `feature/external-api` | اتصال به سرویس نرخ ارز |
| `hotfix/error-messages` | یکدست‌سازی پیام‌های خطا |
| `feature/error-codes` | افزودن کدهای 405، 415، 422، 429 و 502 (با حل تعارض Merge) |
| `docs/documentation` | مستندات README و مجموعه درخواست‌های HTTP |

هر قابلیت روی شاخه مجزا توسعه یافته و با `--no-ff` وارد `main` شده است تا تاریخچه و Merge Commitها قابل پیگیری باشند. یک Conflict واقعی در `SystemController.ErrorDemo` هنگام ادغام `feature/error-codes` با تغییرات `hotfix/error-messages` رخ داد و به‌صورت دستی حل شد. یک کامیت آزمایشی نیز با `git revert` برگشت داده شده است.

نسخه پایدار با تگ `v1.0.0` مشخص شده است.

---

## مجوز

این پروژه تحت مجوز [MIT](LICENSE) منتشر شده است.
