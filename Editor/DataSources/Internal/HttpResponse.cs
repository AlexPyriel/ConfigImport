namespace GDF.ConfigImport
{
    /// <summary>Outcome of one HTTP call: a status and body, or a transport error when no response arrived.</summary>
    internal readonly struct HttpResponse
    {
        internal HttpResponse(int status, string body, string transportError)
        {
            Status = status;
            Body = body;
            TransportError = transportError;
        }

        /// <summary>HTTP status; 0 when no response arrived.</summary>
        internal int Status { get; }

        /// <summary>Response body decoded as UTF-8.</summary>
        internal string Body { get; }

        /// <summary>Why no response arrived (offline, timeout); <see langword="null"/> when one did.</summary>
        internal string TransportError { get; }
    }
}
