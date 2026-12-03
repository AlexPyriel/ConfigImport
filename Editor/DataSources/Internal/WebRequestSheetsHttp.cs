using System;
using System.Text;
using System.Threading;
using UnityEngine.Networking;

namespace GDF.ConfigImport
{
    /// <summary>
    /// <see cref="ISheetsHttp"/> over <see cref="UnityWebRequest"/> with a timeout. Unity's own network stack falls back
    /// to IPv4 when IPv6 does not connect, which <c>HttpWebRequest</c> in Unity does not, so a network with broken IPv6
    /// does not stall every request. Bodies are decoded as UTF-8 explicitly, so the result does not depend on the
    /// system code page.
    /// </summary>
    internal sealed class WebRequestSheetsHttp : ISheetsHttp
    {
        private const int TIMEOUT_SECONDS = 30;
        private const int POLL_MILLISECONDS = 10;

        public HttpResponse Get(string url, string apiKey)
        {
            try
            {
                using UnityWebRequest request = UnityWebRequest.Get(url);
                request.timeout = TIMEOUT_SECONDS;
                request.SetRequestHeader("X-goog-api-key", apiKey ?? string.Empty);

                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                while (!operation.isDone)
                    Thread.Sleep(POLL_MILLISECONDS);

                // A reply with an error status still carries its body; only a missing reply is a transport error.
                if (request.responseCode == 0)
                    return new HttpResponse(0, null, string.IsNullOrEmpty(request.error) ? "No response." : GoogleCredentials.Mask(request.error, apiKey));

                byte[] data = request.downloadHandler?.data;
                string body = data == null ? string.Empty : new UTF8Encoding(false).GetString(data);
                return new HttpResponse((int)request.responseCode, body, null);
            }
            catch (Exception exception)
            {
                return new HttpResponse(0, null, GoogleCredentials.Mask(exception.Message, apiKey));
            }
        }
    }
}
