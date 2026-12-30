# StudyHub API | برنامه‌ریز مطالعه

پروژه آموزشی درس Web API با زبان C# و ASP.NET Core (.NET 10).
این API علاوه بر ثبت و مدیریت برنامه‌های مطالعه، داده‌های چهار سرویس عمومی واقعی را دریافت می‌کند.

## پیش‌نیاز و اجرا

- .NET 10 SDK (نسخه آزموده‌شده: 10.0.405)
- VS Code یا Visual Studio (اختیاری)
- Git برای مشاهده تاریخچه کامیت‌ها
- اینترنت فقط برای endpointهای سرویس‌های خارجی
- هیچ پکیج NuGet اضافی، دیتابیس، Docker یا API key خارجی لازم نیست.

پس از باز کردن پوشه پروژه در ترمینال:

```bash
dotnet build
dotnet run --urls http://localhost:5080
```

این آدرس را در مرورگر باز کنید: http://localhost:5080/api/info/health

برای آزمایش همه مسیرها، فایل `StudyHub.http` را در VS Code با افزونه REST Client یا در Visual Studio باز کنید؛ یا از Postman و curl استفاده کنید. فقط درخواست‌های GET را می‌توان مستقیم در نوار آدرس مرورگر اجرا کرد.

## ۱۶ endpoint

| Method | Path | کار |
|---|---|---|
| GET | /api/info | معرفی و مسیرها |
| GET | /api/info/health | وضعیت سرور |
| GET | /api/tasks?completed=false | نمایش و فیلتر برنامه‌ها |
| GET | /api/tasks/1 | یک برنامه |
| POST | /api/tasks | ایجاد برنامه |
| PUT | /api/tasks/1 | ویرایش برنامه |
| PATCH | /api/tasks/1/complete | تکمیل برنامه |
| DELETE | /api/tasks/1 | حذف برنامه |
| GET | /api/tasks/stats | خلاصه زمان مطالعه و وضعیت |
| GET | /api/explore/weather?latitude=35.69&longitude=51.39 | آب‌وهوای فعلی |
| GET | /api/explore/forecast?latitude=35.69&longitude=51.39&days=3 | پیش‌بینی چند روزه |
| GET | /api/explore/books?q=computer%20networks&limit=3 | جستجوی کتاب |
| GET | /api/explore/rates?from=USD&to=EUR | نرخ مرجع ارز |
| GET | /api/explore/convert?amount=100&from=USD&to=EUR | تبدیل ارز با محاسبه سمت سرور |
| GET | /api/explore/holidays?country=US | تعطیلات عمومی کشور در سال جاری |
| GET | /api/admin/summary | خلاصه مدیریتی محافظت‌شده |

### نمونه ثبت برنامه

```bash
curl -X POST http://localhost:5080/api/tasks -H 'Content-Type: application/json' -d '{"title":"Learn Web API","course":"Programming","minutes":45}'
```

در Windows PowerShell می‌توانید از این فرمان استفاده کنید:

```powershell
Invoke-RestMethod -Method Post -Uri http://localhost:5080/api/tasks -ContentType 'application/json' -Body '{"title":"Learn Web API","course":"Programming","minutes":45}'
```

پاسخ موفق شامل HTTP 201 و شناسه برنامه است. اطلاعات آزمایشی در حافظه ذخیره می‌شوند و با راه‌اندازی مجدد سرور به حالت اولیه برمی‌گردند.

## سرویس‌های واقعی خارجی

- [Open-Meteo](https://open-meteo.com/en/docs) — وضعیت آب‌وهوا و پیش‌بینی؛ منبع داده هواشناسی Open-Meteo.
- [Open Library](https://openlibrary.org/dev/docs/api/search) — اطلاعات کتاب و نویسنده (نه متن کتاب).
- [Frankfurter](https://frankfurter.dev/) — نرخ‌های مرجع ارز، نه قیمت لحظه‌ای خرید و فروش.
- [Nager.Holidays](https://github.com/nager/Nager.Date) — تعطیلات عمومی؛ پوشش کشورها و بازه زمانی تابع سرویس است.

کلاس `PublicApiClient` با HttpClient و async/await به سرویس‌ها درخواست HTTPS می‌فرستد؛ پاسخ JSON واقعی را برمی‌گرداند. ورودی‌ها پیش از ارسال اعتبارسنجی می‌شوند. در صورت قطع اینترنت یا خطای سرویس، پاسخ ساختگی به جای اطلاعات واقعی ارائه نمی‌شود.

## مدیریت خطا

| کد | مثال |
|---|---|
| 200 | خواندن یا ویرایش موفق |
| 201 | ثبت برنامه جدید |
| 204 | حذف موفق |
| 400 | مقدار نامعتبر (مانند minutes=0 یا عرض جغرافیایی 100) |
| 403 | درخواست بدون کلید مجاز به /api/admin/summary |
| 404 | شناسه برنامه یا مسیر ناموجود |
| 405 | استفاده از POST برای مسیر فقط GET |
| 409 | ایجاد برنامه با عنوان و درس تکراری |
| 429 | محدودیت تعداد درخواست سرویس خارجی |
| 502 | خطا یا پاسخ نامعتبر سرویس خارجی |
| 504 | پایان مهلت پاسخ سرویس خارجی |

برای تست 403 کافی است بدون هدر به مسیر admin درخواست بزنید. برای حالت مجاز، کلید آزمایشی را هنگام اجرای سرور تعیین کنید. این مکانیزم نمایشی است، سیستم احراز هویت production نیست؛ هیچ کلید واقعی در پروژه ثبت نشده است.

Linux/macOS:
```bash
StudyHub__AdminKey=demo-only dotnet run --urls http://localhost:5080
curl -H 'X-StudyHub-Key: demo-only' http://localhost:5080/api/admin/summary
```

Windows PowerShell:
```powershell
$env:StudyHub__AdminKey = 'demo-only'
dotnet run --urls http://localhost:5080
# در ترمینال جدید:
Invoke-RestMethod http://localhost:5080/api/admin/summary -Headers @{'X-StudyHub-Key'='demo-only'}
```

## راهنمای دفاع پروژه

- `Program.cs`: تنظیم سرویس‌ها، افزودن Controllerها و مسیریابی با MapControllers.
- `Controllers/`: چهار کلاس که از `ControllerBase` ارث می‌برند. ویژگی `[ApiController]` رفتار Web API و اعتبارسنجی خودکار را فراهم می‌کند، و `[HttpGet]`، `[HttpPost]`، `[HttpPut]`، `[HttpPatch]` و `[HttpDelete]` متد HTTP را مشخص می‌کنند.
- `Models/StudyTask.cs`: مدل برنامه مطالعه و قواعد اعتبارسنجی درخواست.
- `Services/StudyTaskStore.cs`: عملیات CRUD روی فهرست مستقل از Controller.
- `Services/PublicApiClient.cs`: ارتباط HTTP با سرویس‌های خارجی و مدیریت خطا.
- `StudyHub.http`: درخواست‌های آماده برای ارائه.
- `tests/smoke_test.py`: آزمایش خودکار HTTP با Python 3 (فقط کتابخانه استاندارد).

### تست واقعی

در حالی که سرور روی پورت 5080 اجرا می‌شود، از ترمینال مجزا:

```bash
python tests/smoke_test.py
python tests/smoke_test.py --live
```

برای آزمون حالت admin مجاز، علاوه بر کلید سرور، متغیر `STUDYHUB_TEST_ADMIN_KEY` را با همان مقدار در ترمینال تست تنظیم کنید.

در ۳۰ دسامبر ۲۰۲۶، build بدون خطا و هشدار انجام شد. ۳۴ بررسی HTTP با حالت مجاز admin و اتصال زنده به هر چهار سرویس عمومی موفق شدند. اجرای زنده در آینده به دسترسی شبکه و سلامت سرویس‌های خارجی وابسته است.

## تاریخچه Git

برای دیدن کامیت‌های واقعی و تفاوت مراحل توسعه:
```bash
git log --oneline
git show --stat HEAD
```
