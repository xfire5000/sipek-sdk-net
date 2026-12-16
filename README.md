# Sipek.Transport

کلاینت وب‌سرویس شرکت‌های حمل و نقل سیپک برای .NET Framework 4.6+ و .NETهای جدیدتر (`netstandard2.0`). وابستگی JSON آن `Newtonsoft.Json` است.

[مستندات ورودی‌ها، پاسخ‌ها و خطاهای HTTP](docs/README.md)

## نصب روی .NET Framework 4.6

برای نصب از فایل `Sipek.Transport.1.1.0.nupkg`، پوشهٔ فایل را به منابع NuGet در Visual Studio اضافه کنید. در Package Manager Console، نام منبع و پروژهٔ مقصد را مشخص کنید.

```powershell
Install-Package Sipek.Transport -Version 1.1.0 -Source "C:\NuGetPackages" -ProjectName "MyProject"
```

این نسخه فایل `lib/net46/Sipek.Transport.dll` و وابستگی `Newtonsoft.Json` را در فرادادهٔ NuGet دارد. برای دریافت وابستگی باید به منبعی که آن را دارد، مانند nuget.org، دسترسی داشته باشید. اگر پروژه از `packages.config` استفاده می‌کند و دستور بالا وابستگی را در منبع محلی پیدا نکرد، ابتدا `Newtonsoft.Json` نسخهٔ `13.0.3` را از nuget.org نصب کنید.

پس از انتشار در nuget.org، کافی است `Install-Package Sipek.Transport -Version 1.1.0` را اجرا کنید. برای ساخت فایل از ریشهٔ مخزن پکیج، دستور `dotnet pack Sipek.Transport/Sipek.Transport.csproj -c Release -o ./artifacts` را اجرا کنید. فایل خروجی در `artifacts/` قرار می‌گیرد.

## آماده‌سازی

نشانی سازنده ریشهٔ سایت است. SDK پیشوند `/api/v1/transport-api` را اضافه می‌کند. توکن‌ها را از تنظیمات امن برنامه بخوانید. هر قطعه‌کد را جداگانه با کلاینت مربوط اجرا کنید. مقادیر، از جمله نشانی، شناسه‌ها و تاریخ، نمایشی‌اند.

- برای استعلام، رزرو و مصرف از توکن عملیاتی همکار و کد سازمانی شرکت استفاده کنید. مدیر سیپک توکن همکار را از `POST /api/v1/admin/transport-tokens` صادر می‌کند. برای نرم‌افزار تعریف‌شده بدنه‌ای مانند `{"software":"almas"}` و برای نرم‌افزار دیگر بدنه‌ای مانند `{"software":"other","name":"بارنامه سپهر"}` بفرستید. با توکن نرم‌افزاری اختصاصی شرکت می‌توانید آرگومان کد سازمانی را حذف کنید.
- برای عملیات صدور از توکن نرم‌افزاری اختصاصی همان شرکت استفاده کنید.
- برای ثبت شرکت از توکن ثبت‌کننده استفاده کنید. مدیر سیپک آن را از `POST /api/v1/admin/transport-registrar-tokens` صادر می‌کند.

```csharp
using System.Threading;
using Newtonsoft.Json.Linq;
using Sipek.Transport;
```

فراخوانی‌های نمونه را داخل متد `async` قرار دهید. هنگام پایان کار، کلاینت‌ها را با `Dispose()` یا بلوک `using` آزاد کنید.

```csharp
const string baseUrl = "https://example.com";
var permitClient = new TransportClient(baseUrl, "YOUR_PARTNER_TOKEN");
var issuanceClient = new TransportClient(baseUrl, "YOUR_COMPANY_SOFTWARE_TOKEN");
var registrarClient = new TransportClient(baseUrl, "YOUR_REGISTRAR_TOKEN");
```

SDK پاسخ کامل را به‌صورت `JObject` برمی‌گرداند. نمونه‌های JSON زیر فیلدهای اصلی را نشان می‌دهند. فایل پاسخ کامل در انتهای هر بخش آمده است.

## مجوز بارنامه

این اطلاعات مشترک بارنامه در مثال استعلام و مصرف استفاده می‌شوند.

```csharp
const string organizationCode = "ORG-777";
var waybill = new JObject
{
    ["sender_national_code"] = "0012345679",
    ["receiver_national_code"] = "10260623001",
    ["origin"] = new JObject { ["city_id"] = 301, ["postal_code"] = "8915612345" },
    ["destination"] = new JObject { ["city_id"] = 12, ["postal_code"] = "1115612345" },
    ["cargo_code"] = "1110200",
    ["fleet_smart_number"] = "1234567",
    ["driver_national_code"] = "0084575948"
};
```

### استعلام مجوز

`POST /permits/inquiry`

شمارهٔ مجوز، طرف بارنامه (`sender` یا `receiver`) و مشخصات بارنامه را بفرستید. مقدار `usable` تعیین می‌کند آیا مصرف مجوز برای همین بارنامه ممکن است. پاسخ `200 OK` حتی می‌تواند `usable: false` داشته باشد. در این حالت، `problems` نام فیلد را به پیام فارسی وصل می‌کند. استعلام ظرفیت مجوز را تغییر نمی‌دهد.

```csharp
JObject result = await permitClient.InquireAsync(
    "4820193746", "sender", waybill, organizationCode, CancellationToken.None);
```

**پاسخ `200 OK` برای مجوز قابل استفاده**

```json
{
  "data": {"id": 42, "code": "4820193746", "remaining_count": 1},
  "usable": true,
  "problems": {}
}
```

[بدنهٔ درخواست](docs/requests/inquire-permit.json) · [پاسخ کامل قابل استفاده](docs/responses/inquire-permit.200.json) · [پاسخ کامل غیرقابل استفاده](docs/responses/inquire-permit-unusable.200.json)

### رزرو مجوز

`POST /permits/reserve`

شمارهٔ مجوز، طرف بارنامه و کد ملی یا شناسهٔ ملی صاحب همان مجوز را بفرستید. رزرو یک ظرفیت را تا `reservation.expires_at` برای شرکت نگه می‌دارد. برای دو مجوز متفاوت، متد را یک‌بار برای هر طرف فراخوانی کنید. اگر یک مجوز برای هر دو طرف صادر شده، یک رزرو کافی است.

```csharp
JObject result = await permitClient.ReserveAsync(
    "4820193746", "sender", "0012345679", organizationCode, CancellationToken.None);
```

**پاسخ `201 Created`**

```json
{
  "data": {"id": 42, "code": "4820193746"},
  "reservation": {"id": 7, "expires_at": "2027-01-15T09:30:00.000000Z"}
}
```

[بدنهٔ درخواست](docs/requests/reserve-permit.json) · [پاسخ کامل](docs/responses/reserve-permit.201.json)

### مصرف مجوزها و ثبت بارنامه

`POST /permits/use`

بعد از رزرو و بررسی `usable` هر دو مجوز، شمارهٔ مجوز فرستنده و گیرنده را همراه مشخصات بارنامه بفرستید. کرایه‌ها به ریال‌اند. در پاسخ، `data.id` شناسهٔ ثبت مصرف و `data.waybill` مشخصات بارنامه است. اگر عملیات رد شود، ظرفیت هیچ‌یک از مجوزها کم نمی‌شود.

```csharp
var issued = (JObject)waybill.DeepClone();
issued["waybill_number"] = "1405-778899";
issued["waybill_serial"] = "B-12";
issued["base_fare"] = 40000000;
issued["total_fare"] = 46000000;
JObject result = await permitClient.UsePermitsAsync(
    "4820193746", "7310028465", issued, organizationCode, CancellationToken.None);
```

**پاسخ `201 Created`**

```json
{
  "data": {"id": 51, "waybill": {"waybill_number": "1405-778899"}, "sender_permit": {"remaining_count": 0}, "receiver_permit": {"remaining_count": 0}}
}
```

[بدنهٔ درخواست](docs/requests/use-permits.json) · [پاسخ کامل](docs/responses/use-permits.201.json) · [نمونهٔ خطای نبود رزرو](docs/responses/use-permits.422.json)

## صدور مجوز

برای مثال‌های پرداخت، پیگیری و تأیید، مقدار `requestId` را با `data.id` درخواست ثبت‌شده جایگزین کنید.

```csharp
long requestId = 42;
```

### استعلام شمارهٔ گیرنده

`POST /permits/issuance/lookup`

شمارهٔ همراه صاحب کالا را به‌صورت رشته بفرستید. `registered` وجود حساب را نشان می‌دهد. اگر `identity_required` برابر `true` بود، کد ملی معتبر همان شخص را در فرم ثبت درخواست وارد کنید. `identity_fee` به تومان است.

```csharp
JObject result = await issuanceClient.LookupPermitRecipientAsync("09121234567");
```

**پاسخ `200 OK`**

```json
{
  "registered": false,
  "identity_required": true,
  "identity_fee": 23000
}
```

[بدنهٔ درخواست](docs/requests/lookup-permit-recipient.json) · [پاسخ کامل](docs/responses/lookup-permit-recipient.200.json)

### ثبت درخواست صدور

`POST /permits/issuance`

شمارهٔ همراه، نقش صاحب کالا، تعداد مجوز و تاریخ شروع میلادی را بفرستید. دست‌کم یکی از `is_sender` و `is_receiver` باید `true` باشد. تاریخ نمایشی را با تاریخ معتبر از امروز به بعد جایگزین کنید. `data.id` را برای پرداخت، پیگیری و تأیید ذخیره کنید. `data.amount_due` مبلغ قابل پرداخت به تومان است.

```csharp
JObject result = await issuanceClient.RegisterPermitAsync(new JObject
{
    ["mobile"] = "09121234567",
    ["national_code"] = "0012345679",
    ["is_sender"] = true,
    ["is_receiver"] = false,
    ["count"] = 1,
    ["starts_on"] = "2027-01-15"
});
requestId = (long)result["data"]["id"];
```

**پاسخ `201 Created`**

```json
{
  "data": {"id": 42, "status": "pending", "code": null, "amount_due": 78000}
}
```

[بدنهٔ درخواست](docs/requests/register-permit.json) · [پاسخ کامل](docs/responses/register-permit.201.json)

### پرداخت درخواست صدور

`POST /permits/issuance/{id}/pay`

شناسهٔ درخواست را بفرستید. نام درگاه و نشانی بازگشت اختیاری‌اند. وقتی کیف پول مبلغ را پوشش دهد، `payment` و `redirect` برابر `null` هستند. اگر `redirect` مقدار داشت، مرورگر را مطابق `action`، `method` و `inputs` آن هدایت کنید. پس از پرداخت، وضعیت درخواست را پیگیری کنید.

```csharp
JObject result = await issuanceClient.PayPermitRequestAsync(requestId);
```

**پاسخ `200 OK` برای پرداخت از کیف پول**

```json
{
  "data": {"id": 42, "status": "verifying"},
  "payment": null,
  "redirect": null
}
```

**پاسخ `200 OK` برای پرداخت از درگاه**

```json
{
  "data": {"id": 42, "status": "pending"},
  "payment": {"id": 73, "amount": 78000},
  "redirect": {"action": "https://example.com/api/v1/payments/73/pay?expires=1800000000&signature=DEMO_SIGNATURE", "method": "GET", "inputs": []}
}
```

[بدنهٔ درخواست](docs/requests/pay-permit-request.json) · [پاسخ کامل کیف پول](docs/responses/pay-permit-request-wallet.200.json) · [پاسخ کامل درگاه](docs/responses/pay-permit-request-gateway.200.json)

### پیگیری وضعیت درخواست

`GET /permits/issuance/{id}`

شناسهٔ درخواست را از پاسخ ثبت بردارید. `pending` یعنی در انتظار پرداخت، `verifying` یعنی در حال احراز گیرنده و `awaiting_consent` یعنی در انتظار تأیید صاحب کالا. `issued` نشان‌دهندهٔ صدور است و شمارهٔ مجوز در `data.code` می‌آید. `expired` و `cancelled` به‌ترتیب پایان مهلت تأیید و لغو درخواست را نشان می‌دهند.

```csharp
JObject result = await issuanceClient.GetPermitRequestAsync(requestId);
string status = (string)result["data"]["status"];
```

**پاسخ `200 OK` در انتظار تأیید**

```json
{
  "data": {"id": 42, "status": "awaiting_consent", "code": null, "confirmation_link_expires_at": "2027-01-16T08:10:00.000000Z"}
}
```

[درخواست HTTP بدون بدنه](docs/requests/get-permit-request.http) · [پاسخ کامل](docs/responses/get-permit-request.200.json)

### تأیید پیامکی درخواست

`POST /permits/issuance/{id}/confirm`

در وضعیت `awaiting_consent`، کد شش‌رقمی واردشده توسط صاحب کالا را به‌صورت رشته بفرستید. کد یک‌بارمصرف است و مهلت و سقف پنج تلاش آن با تأیید از طریق لینک مشترک‌اند. در پاسخ موفق، شمارهٔ مجوز را از `data.code` و زمان شروع اعتبار را از `data.starts_at` بخوانید.

```csharp
JObject result = await issuanceClient.ConfirmPermitRequestAsync(requestId, "123456");
string permitCode = (string)result["data"]["code"];
```

**پاسخ `200 OK` پس از تأیید**

```json
{
  "data": {"id": 42, "status": "issued", "code": "4820193746", "starts_at": "2027-01-15T08:20:00.000000Z"}
}
```

[بدنهٔ درخواست](docs/requests/confirm-permit-request.json) · [پاسخ کامل](docs/responses/confirm-permit-request.200.json)

## شرکت حمل‌ونقل

### ثبت شرکت حمل‌ونقل

`POST /companies`

با توکن ثبت‌کننده، نام و شناسهٔ ملی شرکت، مشخصات مدیرعامل و کد سازمانی را بفرستید. `data.company_id` شناسهٔ شرکت و `data.id` شناسهٔ حساب مدیرعامل است. توکن نرم‌افزاری شرکت فقط در همین پاسخ در `token` نمایش داده می‌شود. آن را امن ذخیره کنید. مقدار `null` در `token_expires_at` یعنی توکن بدون تاریخ انقضا صادر شده است.

```csharp
JObject result = await registrarClient.RegisterCompanyAsync(new JObject
{
    ["name"] = "باربری نمونه",
    ["national_id"] = "12345678901",
    ["ceo_name"] = "مدیر نمونه",
    ["ceo_national_code"] = "0084575948",
    ["ceo_mobile"] = "09121110000",
    ["organization_code"] = "ORG-777"
});
```

**پاسخ `201 Created`**

```json
{
  "data": {"id": 20, "company_id": 8, "company_name": "باربری نمونه", "organization_code": "ORG-777"},
  "token": "REPLACE_WITH_COMPANY_SOFTWARE_TOKEN",
  "token_expires_at": null
}
```

[بدنهٔ درخواست](docs/requests/register-company.json) · [پاسخ کامل](docs/responses/register-company.201.json)

## خطاهای HTTP

خطاهای HTTP در `ApiException` با `StatusCode`، `Message`، `Body`، `Errors` و `RetryAfterSeconds` در دسترس‌اند. در خطای اعتبارسنجی `422`، `errors` برای هر فیلد یک آرایهٔ پیام دارد. در `429` مدت انتظار را از `Retry-After` بخوانید. [جزئیات خطاها](docs/README.md#خطاهای-http)
