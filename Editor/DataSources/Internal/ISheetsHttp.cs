namespace GDF.ConfigImport
{
    /// <summary>HTTP calls of the Google data sources; tests replace it.</summary>
    internal interface ISheetsHttp
    {
        /// <summary>Sends a GET, or a form POST when <paramref name="formBody"/> is set.</summary>
        /// <param name="url">Request URL.</param>
        /// <param name="formBody">URL-encoded form body, or <see langword="null"/> for a GET.</param>
        /// <param name="bearerToken">OAuth access token, or <see langword="null"/>.</param>
        /// <returns>The response, or a transport error.</returns>
        HttpResponse Send(string url, string formBody, string bearerToken);
    }
}
