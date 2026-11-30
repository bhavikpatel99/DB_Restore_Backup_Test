using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DatabaseBackupRestoreTool.Tests.Fakes
{
    /// <summary>Scripted HTTP responses keyed by request path + query; records every request.</summary>
    internal sealed class FakeHttpHandler : HttpMessageHandler
    {
        private readonly Dictionary<string, Func<HttpRequestMessage, HttpResponseMessage>> _routes = new Dictionary<string, Func<HttpRequestMessage, HttpResponseMessage>>();

        public List<HttpRequestMessage> Requests { get; } = new List<HttpRequestMessage>();

        public Func<HttpRequestMessage, Exception> Throw { get; set; }

        public FakeHttpHandler On(string pathAndQuery, HttpStatusCode status, string json, params KeyValuePair<string, string>[] headers)
        {
            _routes[pathAndQuery] = request =>
            {
                var response = new HttpResponseMessage(status) { Content = new StringContent(json ?? string.Empty, Encoding.UTF8, "application/json"), RequestMessage = request };
                foreach (KeyValuePair<string, string> header in headers)
                {
                    response.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }

                return response;
            };
            return this;
        }

        public static KeyValuePair<string, string> Header(string name, string value)
        {
            return new KeyValuePair<string, string>(name, value);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            if (Throw != null)
            {
                Exception exception = Throw(request);
                if (exception != null)
                {
                    throw exception;
                }
            }

            Func<HttpRequestMessage, HttpResponseMessage> route;
            string key = request.RequestUri.PathAndQuery;
            return Task.FromResult(_routes.TryGetValue(key, out route)
                ? route(request)
                : new HttpResponseMessage(HttpStatusCode.NotFound) { Content = new StringContent("{\"message\":\"Not Found (no fake route for " + key + ")\"}") });
        }
    }
}
