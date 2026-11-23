using System;
using System.Collections.Generic;

namespace GDF.ConfigImport.Tests
{
    /// <summary>Scripted HTTP: answers each call with the next queued response and records the requests.</summary>
    internal sealed class FakeHttp : ISheetsHttp
    {
        private readonly Queue<HttpResponse> _responses = new();

        internal List<(string Url, string Form, string Token)> Requests { get; } = new();

        internal void Reply(int status, string body) => _responses.Enqueue(new HttpResponse(status, body, null));

        internal void Offline() => _responses.Enqueue(new HttpResponse(0, null, "No route to host (test)."));

        public HttpResponse Send(string url, string formBody, string bearerToken)
        {
            Requests.Add((url, formBody, bearerToken));
            if (_responses.Count == 0)
                throw new InvalidOperationException("Unexpected HTTP call: " + url);

            return _responses.Dequeue();
        }
    }
}
