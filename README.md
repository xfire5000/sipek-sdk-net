# Sipek.Transport

کلاینت وب‌سرویس شرکت‌های حمل و نقل سیپک برای .NET Framework 4.6+ و .NETهای جدیدتر (`netstandard2.0`). وابستگی JSON آن `Newtonsoft.Json` است.

[مستندات ورودی‌ها، پاسخ‌ها و خطاهای HTTP](docs/README.md)

## نصب

پس از انتشار بسته در NuGet از `dotnet add package Sipek.Transport --version 1.1.0` یا `Install-Package Sipek.Transport -Version 1.1.0` استفاده کنید.

برای ساخت و نصب محلی، از ریشهٔ مخزن پکیج `dotnet pack Sipek.Transport/Sipek.Transport.csproj -c Release` را اجرا کنید و بسته را با `dotnet add package Sipek.Transport --version 1.1.0 --source <مسیر-پوشه-nupkg>` اضافه کنید.

## استفاده

مدیر سیپک با `POST /api/v1/admin/transport-tokens` و بدنهٔ `{"software":"almas"}` توکن عملیاتی صادر می‌کند. برای نرم‌افزار خارج از فهرست، مثلاً `{"software":"other","name":"بارنامه سپهر"}` بفرستید. مقدار `token` را از پاسخ دریافت کنید و در تنظیمات سرور نرم‌افزار نگه دارید. برای اتصال هر مشتری کد سازمانی همان شرکت فعال را در تنظیماتش ذخیره کنید و در هر فراخوانی از آن استفاده کنید. آدرس سازنده ریشهٔ سایت است.

```csharp
using System.Threading;
using Newtonsoft.Json.Linq;
using Sipek.Transport;

var waybill = JObject.Parse(@"{
  ""sender_national_code"":""0012345679"",
  ""receiver_national_code"":""10260623001"",
  ""origin"":{""city_id"":301,""postal_code"":""8915612345""},
  ""destination"":{""city_id"":12,""postal_code"":""1115612345""},
  ""cargo_code"":""1110200"",
  ""fleet_smart_number"":""1234567"",
  ""driver_national_code"":""0084575948""
}");

var organizationCode = "ORG-777";
var cancellationToken = CancellationToken.None;
using (var client = new TransportClient("https://example.com", partnerToken))
{
    JObject reservation = await client.ReserveAsync("4820193746", "sender", "0012345679", organizationCode, cancellationToken);
    JObject receiverReservation = await client.ReserveAsync("7310028465", "receiver", "10260623001", organizationCode, cancellationToken);
    JObject inquiry = await client.InquireAsync("4820193746", "sender", waybill, organizationCode, cancellationToken);
    JObject receiverInquiry = await client.InquireAsync("7310028465", "receiver", waybill, organizationCode, cancellationToken);
    if (!(bool)inquiry["usable"] || !(bool)receiverInquiry["usable"])
    {
        // پیام‌های problems هر طرف را کنار فیلد مربوط نشان دهید.
        return;
    }

    var issued = (JObject)waybill.DeepClone();
    issued["waybill_number"] = "1405-778899";
    issued["waybill_serial"] = "B-12";
    issued["base_fare"] = 40000000;
    issued["total_fare"] = 46000000;
    JObject usage = await client.UsePermitsAsync("4820193746", "7310028465", issued, organizationCode, cancellationToken);
}
```

برای شرکت بعدی، با همین کلاینت کد سازمانی آن شرکت را به متد بدهید. هنگام نمایش نتیجه، زمان پایان رزرو را از `reservation.expires_at` و شمارهٔ بارنامه را از `data.waybill.waybill_number` بخوانید. خطای `422` روی `organization_code` یعنی کد ارسال نشده یا به یک حساب یکتای فعال مربوط نیست. برای توکن اختصاصی شرکت می‌توانید از overload قبلی استفاده کنید. اگر هر دو طرف یک شخص و یک مجوز دارند، فقط یک بار آن مجوز را رزرو کنید.

خطاهای HTTP در `ApiException` با `StatusCode`، `Body`، `Errors` و `RetryAfterSeconds` در دسترس‌اند. برای ثبت شرکت، کلاینت جدا با **توکن ثبت‌کننده** بسازید و `RegisterCompanyAsync(company)` را صدا بزنید. پاسخ‌ها `JObject` کامل هستند.

## ثبت و پرداخت مجوز

کلاینت صدور را با توکن نرم‌افزاری اختصاصی همان شرکت بسازید. `startsOn` تاریخ شروع میلادی انتخاب‌شده توسط کاربر در قالب `YYYY-MM-DD` است.

```csharp
using (var client = new TransportClient("https://example.com", companyToken))
{
    const string mobile = "09121234567";
    JObject recipient = await client.LookupPermitRecipientAsync(mobile, cancellationToken);
    var form = new JObject
    {
        ["mobile"] = mobile,
        ["is_sender"] = true,
        ["is_receiver"] = false,
        ["count"] = 1,
        ["starts_on"] = startsOn
    };
    if ((bool)recipient["identity_required"])
    {
        form["national_code"] = recipientNationalCode;
    }

    JObject permit = await client.RegisterPermitAsync(form, cancellationToken);
    long id = (long)permit["data"]["id"];
    JObject payment = await client.PayPermitRequestAsync(id, cancellationToken: cancellationToken);
    JObject status = await client.GetPermitRequestAsync(id, cancellationToken);
}
```

`PayPermitRequestAsync` آرگومان‌های اختیاری `gateway` و `callbackUrl` را می‌پذیرد. در صورت وجود `redirect` در پاسخ پرداخت، مرورگر را مطابق اطلاعات آن به درگاه هدایت کنید. وضعیت را با شناسهٔ ذخیره‌شده پیگیری کنید. در وضعیت `awaiting_consent`، اگر صاحب کالا کد شش‌رقمی پیامک را در نرم‌افزار وارد کرد، همان کد را به‌صورت رشته بفرستید.

```csharp
JObject confirmed = await client.ConfirmPermitRequestAsync(id, otp, cancellationToken);
string permitCode = (string)confirmed["data"]["code"];
```

کد فقط یک‌بار قابل استفاده است و مهلت و سقف پنج تلاش با تأیید از طریق لینک مشترک‌اند.
