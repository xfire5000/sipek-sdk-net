using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Shahrah.Transport
{
    public sealed class TransportClient : IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly bool _ownsHttpClient;
        private readonly Uri _baseUri;
        private readonly string _token;

        public TransportClient(string baseUrl, string token, HttpClient httpClient = null)
        {
            if (string.IsNullOrWhiteSpace(baseUrl) || !Uri.TryCreate(baseUrl, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("Base URL must be an absolute HTTP or HTTPS URL.", nameof(baseUrl));
            }
            if (string.IsNullOrWhiteSpace(token))
            {
                throw new ArgumentException("Token is required.", nameof(token));
            }

            _baseUri = new Uri(baseUrl.TrimEnd('/') + "/api/v1/transport-api/");
            _token = token;
            _httpClient = httpClient ?? new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            _ownsHttpClient = httpClient == null;
        }

        public Task<JObject> InquireAsync(string permitCode, string side, JObject waybill, CancellationToken cancellationToken = default(CancellationToken))
        {
            return InquireAsync(permitCode, side, waybill, null, cancellationToken);
        }

        public Task<JObject> InquireAsync(string permitCode, string side, JObject waybill, string organizationCode, CancellationToken cancellationToken)
        {
            var body = Copy(waybill);
            body["permit_code"] = permitCode;
            body["side"] = side;
            return PostAsync("permits/inquiry", body, cancellationToken, organizationCode);
        }

        public Task<JObject> ReserveAsync(string permitCode, string side, string nationalCode, CancellationToken cancellationToken = default(CancellationToken))
        {
            return ReserveAsync(permitCode, side, nationalCode, null, cancellationToken);
        }

        public Task<JObject> ReserveAsync(string permitCode, string side, string nationalCode, string organizationCode, CancellationToken cancellationToken)
        {
            return PostAsync("permits/reserve", new JObject
            {
                ["permit_code"] = permitCode,
                ["side"] = side,
                ["national_code"] = nationalCode
            }, cancellationToken, organizationCode);
        }

        public Task<JObject> UsePermitsAsync(string senderPermitCode, string receiverPermitCode, JObject waybill, CancellationToken cancellationToken = default(CancellationToken))
        {
            return UsePermitsAsync(senderPermitCode, receiverPermitCode, waybill, null, cancellationToken);
        }

        public Task<JObject> UsePermitsAsync(string senderPermitCode, string receiverPermitCode, JObject waybill, string organizationCode, CancellationToken cancellationToken)
        {
            var body = Copy(waybill);
            body["sender_permit_code"] = senderPermitCode;
            body["receiver_permit_code"] = receiverPermitCode;
            return PostAsync("permits/use", body, cancellationToken, organizationCode);
        }

        public Task<JObject> LookupPermitRecipientAsync(string mobile, CancellationToken cancellationToken = default(CancellationToken))
        {
            return PostAsync("permits/issuance/lookup", new JObject { ["mobile"] = mobile }, cancellationToken);
        }

        public Task<JObject> RegisterPermitAsync(JObject permit, CancellationToken cancellationToken = default(CancellationToken))
        {
            return PostAsync("permits/issuance", Copy(permit), cancellationToken);
        }

        public Task<JObject> GetPermitRequestAsync(long id, CancellationToken cancellationToken = default(CancellationToken))
        {
            return SendAsync(HttpMethod.Get, PermitRequestPath(id), null, cancellationToken);
        }

        public Task<JObject> PayPermitRequestAsync(long id, string gateway = null, string callbackUrl = null, CancellationToken cancellationToken = default(CancellationToken))
        {
            return PostAsync(PermitRequestPath(id) + "/pay", new JObject
            {
                ["gateway"] = gateway,
                ["callback_url"] = callbackUrl
            }, cancellationToken);
        }

        public Task<JObject> ConfirmPermitRequestAsync(long id, string otp, CancellationToken cancellationToken = default(CancellationToken))
        {
            return PostAsync(PermitRequestPath(id) + "/confirm", new JObject { ["otp"] = otp }, cancellationToken);
        }

        // This endpoint accepts a registrar token, not a company software token.
        public Task<JObject> RegisterCompanyAsync(JObject company, CancellationToken cancellationToken = default(CancellationToken))
        {
            return PostAsync("companies", Copy(company), cancellationToken);
        }

        private static JObject Copy(JObject value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }
            return (JObject)value.DeepClone();
        }

        private static string PermitRequestPath(long id)
        {
            return "permits/issuance/" + id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private Task<JObject> PostAsync(string path, JObject body, CancellationToken cancellationToken, string organizationCode = null)
        {
            if (organizationCode != null)
            {
                body["organization_code"] = organizationCode;
            }

            return SendAsync(HttpMethod.Post, path, body, cancellationToken);
        }

        private async Task<JObject> SendAsync(HttpMethod method, string path, JObject body, CancellationToken cancellationToken)
        {
            using (var request = new HttpRequestMessage(method, new Uri(_baseUri, path)))
            {
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
                if (body != null)
                {
                    request.Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8, "application/json");
                }

                using (var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false))
                {
                    var content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    JObject result;
                    try
                    {
                        result = JObject.Parse(content);
                    }
                    catch (JsonException exception)
                    {
                        throw new InvalidOperationException("Shahrah returned invalid JSON (HTTP " + (int)response.StatusCode + ").", exception);
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        var retryAfter = response.Headers.RetryAfter?.Delta;
                        throw new ApiException(response.StatusCode, result, retryAfter.HasValue ? (int?)Math.Ceiling(retryAfter.Value.TotalSeconds) : null);
                    }
                    return result;
                }
            }
        }

        public void Dispose()
        {
            if (_ownsHttpClient)
            {
                _httpClient.Dispose();
            }
        }
    }
}
