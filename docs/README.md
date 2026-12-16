# ورودی‌ها و پاسخ‌های وب‌سرویس حمل‌ونقل سیپک

[راهنمای نصب و استفاده از SDK](../README.md)

نشانی پایهٔ HTTP برابر `https://example.com/api/v1/transport-api` است. در سازندهٔ SDK فقط ریشهٔ سایت را بدهید. SDK سرآیندهای `Accept: application/json` و `Authorization: Bearer {token}` را تنظیم می‌کند و برای درخواست‌های `POST` بدنهٔ JSON می‌فرستد.

در جدول، مسیرها نسبت به نشانی پایه‌اند. فایل‌های `requests/` بدنهٔ JSON درخواست را نشان می‌دهند. استعلام وضعیت با `GET` انجام می‌شود و فایل آن خط درخواست و سرآیندها را دارد. مقدار `{id}` در مسیرهای صدور همان `data.id` پاسخ ثبت درخواست است. شمارهٔ انتهای نام هر فایل پاسخ، کد وضعیت HTTP است.

همهٔ مقادیر نمونه نمایشی‌اند. برای فراخوانی، نشانی سرور، توکن، شناسه‌ها و تاریخ را با مقادیر محیط خود جایگزین کنید. کد ملی، شناسهٔ ملی، کد مجوز، کد پستی، شمارهٔ همراه و کد پیامک را به‌صورت رشته بفرستید تا صفر آغازین حفظ شود.

| متد SDK | روش و مسیر HTTP | ورودی | پاسخ |
| --- | --- | --- | --- |
| `InquireAsync` | `POST /permits/inquiry` | [بدنه](requests/inquire-permit.json) | [۲۰۰ قابل استفاده](responses/inquire-permit.200.json)، [۲۰۰ غیرقابل استفاده](responses/inquire-permit-unusable.200.json) |
| `ReserveAsync` | `POST /permits/reserve` | [بدنه](requests/reserve-permit.json) | [۲۰۱](responses/reserve-permit.201.json) |
| `UsePermitsAsync` | `POST /permits/use` | [بدنه](requests/use-permits.json) | [۲۰۱](responses/use-permits.201.json)، [۴۲۲ بدون رزرو](responses/use-permits.422.json) |
| `RegisterCompanyAsync` | `POST /companies` | [بدنه](requests/register-company.json) | [۲۰۱](responses/register-company.201.json) |
| `LookupPermitRecipientAsync` | `POST /permits/issuance/lookup` | [بدنه](requests/lookup-permit-recipient.json) | [۲۰۰](responses/lookup-permit-recipient.200.json) |
| `RegisterPermitAsync` | `POST /permits/issuance` | [بدنه](requests/register-permit.json) | [۲۰۱](responses/register-permit.201.json) |
| `GetPermitRequestAsync` | `GET /permits/issuance/{id}` | [درخواست بدون بدنه](requests/get-permit-request.http) | [۲۰۰](responses/get-permit-request.200.json) |
| `PayPermitRequestAsync` | `POST /permits/issuance/{id}/pay` | [بدنه](requests/pay-permit-request.json) | [۲۰۰ کیف پول](responses/pay-permit-request-wallet.200.json)، [۲۰۰ درگاه](responses/pay-permit-request-gateway.200.json) |
| `ConfirmPermitRequestAsync` | `POST /permits/issuance/{id}/confirm` | [بدنه](requests/confirm-permit-request.json) | [۲۰۰](responses/confirm-permit-request.200.json) |

## استعلام، رزرو و مصرف مجوز

- با **توکن عملیاتی همکار**، در هر سه عملیات `organization_code` شرکت فعال را بفرستید. کد حداکثر ۳۲ نویسه و شامل حروف لاتین، رقم و خط تیره است. با **توکن نرم‌افزاری اختصاصی شرکت**، این فیلد اختیاری است و در صورت ارسال باید به همان شرکت تعلق داشته باشد.
- `side` برابر `sender` یا `receiver` است. `permit_code` و کدهای مجوز در مصرف رشته‌های ۱۰ رقمی‌اند. در رزرو، `national_code` کد ملی ۱۰ رقمی یا شناسهٔ ملی ۱۱ رقمی صاحب مجوز همان طرف است. در استعلام، API صاحب مجوز را از کد ملی یا شناسهٔ ملی طرف متناظر بارنامه تشخیص می‌دهد.
- در استعلام و مصرف، مشخصات دو طرف، `origin.city_id`، `destination.city_id`، `cargo_code`، `fleet_smart_number` و `driver_national_code` الزامی‌اند. شناسه‌های شهر از `GET /api/v1/cities` و کد کالا از فهرست کالاهای سیپک می‌آیند. شمارهٔ هوشمند ناوگان رشته‌ای رقمی تا ۲۰ نویسه و کد ملی راننده رشته‌ای ۱۰ رقمی است. کد پستی هر طرف اختیاری و در صورت ارسال ۱۰ رقمی است. اگر مجوز کد پستی را محدود کرده، همان کد را بفرستید.
- مصرف به `waybill_number` و `waybill_serial` (هرکدام تا ۳۰ نویسه)، `base_fare` و `total_fare` هم نیاز دارد. کرایه‌ها عدد صحیح نامنفی به ریال‌اند و کرایهٔ کل باید دست‌کم برابر کرایهٔ پایه باشد.
- رزرو یک ظرفیت را تا `reservation.expires_at` نگه می‌دارد. `data.remaining_count` از تفاضل تعداد کل و تعداد مصرف‌شده به دست می‌آید. مصرف به رزرو فعال هر مجوز برای همان شرکت نیاز دارد. اگر یک مجوز برای هر دو طرف صادر شده، همان شماره را برای هر دو طرف بفرستید و فقط یک بار آن را رزرو کنید. در صورت رد شدن مصرف، هیچ ظرفیتی مصرف نمی‌شود.
- استعلام ظرفیت را تغییر نمی‌دهد. در پاسخ `200`، مقدار `usable: false` یعنی مجوز برای این بارنامه قابل استفاده نیست. `problems` نام فیلد را به متن فارسی وصل می‌کند. نمونه‌ای از این حالت، نداشتن رزرو فعال در `problems.reservation` است.

## ثبت شرکت

این مسیر فقط **توکن ثبت‌کننده** را می‌پذیرد. مدیر سیپک آن را از `POST /api/v1/admin/transport-registrar-tokens` صادر می‌کند. `name` و `ceo_name` حداکثر ۲۵۵ نویسه‌اند. `national_id` باید رشتهٔ ۱۱ رقمی یکتا، `ceo_national_code` کد ملی معتبر و `ceo_mobile` رشتهٔ ۱۱ رقمی با پیشوند `09` باشد. `organization_code` یکتا است و همان محدودیت قالب کد سازمانی را دارد. `city_id`، `address` (حداکثر ۵۰۰ نویسه) و `is_active` (بولی) اختیاری‌اند.

توکن نرم‌افزاری شرکت را از `token` پاسخ بگیرید و همان‌جا به‌صورت امن ذخیره کنید. این مقدار فقط در پاسخ ثبت نمایش داده می‌شود. `token_expires_at: null` یعنی توکن تاریخ انقضا ندارد.

## ثبت درخواست صدور، پرداخت و تأیید

۱. هر پنج مسیر `issuance` به **توکن نرم‌افزاری اختصاصی شرکت فعال** نیاز دارند. برای استعلام گیرنده، `mobile` را به‌صورت رشتهٔ ۱۱ رقمی با پیشوند `09` بفرستید. اگر پاسخ `identity_required: true` داشت، هنگام ثبت درخواست، `national_code` معتبر همان شخص را هم بفرستید.

۲. برای ثبت، `mobile`، هر دو پرچم بولی `is_sender` و `is_receiver`، تعداد صحیح `count` و تاریخ میلادی `starts_on` در قالب `YYYY-MM-DD` را بفرستید. دست‌کم یکی از پرچم‌ها باید `true` باشد و تاریخ باید از امروز تا سقف تعیین‌شده توسط مدیر باشد. `validity_hours`، کد ملی یا شناسهٔ ملی طرف مقابل، محدودیت‌های `origin` و `destination`، `cargo_id`، `fleet_smart_number`، `driver_national_code` و `driver_name` اختیاری‌اند. در مبدأ و مقصد می‌توانید `province_id`، `city_id` یا `postal_code` را مشخص کنید. با ارسال نام راننده، کد ملی راننده هم لازم است.

۳. `data.id` را ذخیره کنید و درخواست را پرداخت کنید. مبلغ‌های صدور و پرداخت، از جمله `identity_fee` و `amount_due`، به تومان‌اند. `gateway` و `callback_url` اختیاری‌اند و می‌توانند `null` باشند. اگر موجودی کیف پول کافی باشد، `payment` و `redirect` برابر `null` هستند. برای پرداخت کسری از درگاه، مرورگر را مطابق `redirect.action`، `redirect.method` و `redirect.inputs` هدایت کنید. در نمونهٔ هدایت `GET`، `inputs` آرایهٔ خالی است.

۴. وضعیت را با شناسهٔ درخواست بخوانید. `pending` یعنی در انتظار پرداخت، `verifying` یعنی در حال احراز گیرنده، `awaiting_consent` یعنی در انتظار تأیید صاحب کالا، `issued` یعنی صادرشده، `expired` یعنی مهلت تأیید گذشته و `cancelled` یعنی لغوشده است. پیش از تأیید، `data.code` و `data.owner` در پاسخ صدور `null` هستند.

۵. در `awaiting_consent`، کد پیامک صاحب کالا را به‌صورت رشتهٔ شش‌رقمی در `otp` بفرستید. کد یک‌بارمصرف است و مهلت و سقف پنج تلاش آن با تأیید از طریق لینک مشترک‌اند. در پاسخ موفق، شمارهٔ مجوز در `data.code` است و زمان شروع اعتبار در `data.starts_at` می‌آید. اگر پاسخ تأیید به برنامه نرسید، وضعیت را با `GET` بررسی کنید.

## خطاهای HTTP

بدنهٔ خطا `message` دارد. در خطاهای اعتبارسنجی `422`، `errors` نام فیلد را به آرایه‌ای از پیام‌ها وصل می‌کند. برای خطای مصرف، کلیدهای مربوط به هر طرف با `sender_permit.` یا `receiver_permit.` شروع می‌شوند.

| وضعیت | معنی |
| --- | --- |
| `401` | توکن ارسال نشده، نامعتبر یا منقضی است، یا نوع توکن برای مسیر پذیرفته نمی‌شود. |
| `403` | دسترسی به عملیات مجاز نیست. |
| `404` | مجوز قابل مشاهده نیست، درخواست صدور متعلق به این شرکت نیست، یا درخواست دیگر قابل تأیید نیست. |
| `422` | خطای ورودی یا نامعتبر بودن عملیات برای وضعیت فعلی. |
| `429` | محدودیت تعداد درخواست. زمان انتظار بر حسب ثانیه در سرآیند `Retry-After` می‌آید. [نمونهٔ بدنه](responses/rate-limit.429.json) |
| `500` / `503` | خطای داخلی یا در دسترس نبودن سرویس. |

سقف عمومی ۱۲۰ درخواست در دقیقه است. استعلام شماره، ثبت و پرداخت صدور سقف اضافهٔ ۱۰ درخواست در دقیقه و ۲۰۰ درخواست در روز برای هر حساب دارند که با استعلام‌های پنل مشترک است.
