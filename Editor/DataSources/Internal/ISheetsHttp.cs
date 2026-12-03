namespace GDF.ConfigImport
{
    /// <summary>HTTP calls of the Google Sheets data source; tests replace it.</summary>
    internal interface ISheetsHttp
    {
        /// <summary>Sends a GET with the API key in the <c>X-goog-api-key</c> header, never in the URL.</summary>
        /// <param name="url">Request URL, without the key.</param>
        /// <param name="apiKey">Google API key.</param>
        /// <returns>The response, or a transport error.</returns>
        public HttpResponse Get(string url, string apiKey);
    }
}
