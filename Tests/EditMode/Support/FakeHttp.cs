using System;
using System.Collections.Generic;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Scripted HTTP for the Google Sheets data source.</summary>
    internal sealed class FakeHttp : ISheetsHttp
    {
        private readonly Queue<HttpResponse> _responses = new();

        internal List<(string Url, string ApiKey)> Requests { get; } = new();

        internal void Reply(int status, string body) => _responses.Enqueue(new HttpResponse(status, body, null));

        internal void Offline(string message = "No route to host (test).") => _responses.Enqueue(new HttpResponse(0, null, message));

        public HttpResponse Get(string url, string apiKey)
        {
            Requests.Add((url, apiKey));
            if (_responses.Count == 0)
                throw new InvalidOperationException("Unexpected HTTP call: " + url);

            return _responses.Dequeue();
        }
    }
}
