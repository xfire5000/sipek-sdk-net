using System;
using System.Collections.Generic;
using System.Net;
using Newtonsoft.Json.Linq;

namespace Shahrah.Transport
{
    public sealed class ApiException : Exception
    {
        public HttpStatusCode StatusCode { get; }
        public JObject Body { get; }
        public IDictionary<string, JToken> Errors { get; }
        public int? RetryAfterSeconds { get; }

        public ApiException(HttpStatusCode statusCode, JObject body, int? retryAfterSeconds)
            : base((string)body["message"] ?? "Shahrah API error")
        {
            StatusCode = statusCode;
            Body = body;
            Errors = body["errors"] is JObject errors
                ? errors.ToObject<Dictionary<string, JToken>>()
                : new Dictionary<string, JToken>();
            RetryAfterSeconds = retryAfterSeconds;
        }
    }
}
