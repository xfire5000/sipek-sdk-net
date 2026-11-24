# Shahrah.Transport

کلاینت وب‌سرویس شرکت‌های حمل و نقل شاهراه برای .NET Framework 4.6+ و .NETهای جدیدتر (`netstandard2.0`). وابستگی JSON آن `Newtonsoft.Json` است.

## نصب

پس از انتشار بسته در NuGet: `dotnet add package Shahrah.Transport --version 1.0.0` یا `Install-Package Shahrah.Transport -Version 1.0.0`.

برای ساخت و نصب محلی، در پوشهٔ پروژه `dotnet pack -c Release` را اجرا کنید؛ سپس `dotnet nuget add source <مسیر-پوشه-nupkg> --name ShahrahLocal` و `dotnet add package Shahrah.Transport --version 1.0.0 --source ShahrahLocal`. انتشار عمومی نیازمند حساب و API key در nuget.org است؛ `dotnet nuget push <فایل-nupkg> --api-key <کلید> --source https://api.nuget.org/v3/index.json`.

## استفاده

```csharp
using Newtonsoft.Json.Linq;
using Shahrah.Transport;

var waybill = JObject.Parse(@"{
  ""sender_national_code"":""0012345678"",
  ""receiver_national_code"":""10260623001"",
  ""origin"":{""city_id"":301,""postal_code"":""8915612345""},
  ""destination"":{""city_id"":12,""postal_code"":""1115612345""},
  ""cargo_code"":""1110200"",
  ""fleet_smart_number"":""1234567"",
  ""driver_national_code"":""0084575948""
}");

using (var client = new TransportClient("https://example.com", softwareToken))
{
    JObject inquiry = await client.InquireAsync("4820193746", "sender", waybill);
    JObject reservation = await client.ReserveAsync("4820193746", "sender", "0012345678");
    // مجوز گیرنده را هم جداگانه رزرو کنید، مگر هر دو طرف یک مجوز دارند.
    var issued = (JObject)waybill.DeepClone();
    issued["waybill_number"] = "1405-778899";
    issued["waybill_serial"] = "B-12";
    issued["base_fare"] = 40000000;
    issued["total_fare"] = 46000000;
    JObject usage = await client.UsePermitsAsync("4820193746", "7310028465", issued);
}
```

خطاهای HTTP در `ApiException` با `StatusCode`، `Body`، `Errors` و `RetryAfterSeconds` در دسترس‌اند. برای ثبت شرکت، کلاینت جدا با **توکن ثبت‌کننده** بسازید و `RegisterCompanyAsync(company)` را صدا بزنید. پاسخ‌ها `JObject` کامل هستند.

قرارداد کامل درخواست و پاسخ در `docs/transport-sdk.md` مخزن شاهراه و `docs/transport-api.md` آمده است.
