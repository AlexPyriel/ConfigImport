using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Receives the OAuth redirect on a loopback listener. Connections that send nothing, or a request that is not
    /// the redirect (a browser pre-connect, a favicon), are closed and the wait goes on; the whole wait has a
    /// deadline and can be cancelled, so a silent socket never freezes the editor.
    /// </summary>
    internal static class LoopbackReceiver
    {
        private const int RECEIVE_TIMEOUT_MILLISECONDS = 5000;
        private const int POLL_MILLISECONDS = 50;

        internal static string WaitForCode(TcpListener listener, string expectedState, TimeSpan timeout, Func<bool> cancelled, out string error)
        {
            DateTime deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                if (cancelled != null && cancelled())
                {
                    error = "Sign-in was cancelled.";
                    return null;
                }

                if (!listener.Pending())
                {
                    Thread.Sleep(POLL_MILLISECONDS);
                    continue;
                }

                using Socket socket = listener.AcceptSocket();
                socket.ReceiveTimeout = RECEIVE_TIMEOUT_MILLISECONDS;
                string request;
                try
                {
                    byte[] buffer = new byte[8192];
                    int read = socket.Receive(buffer);
                    request = Encoding.UTF8.GetString(buffer, 0, read);
                }
                catch (SocketException)
                {
                    continue;
                }

                Dictionary<string, string> query = ParseRedirect(request);
                if (query == null)
                {
                    Reply(socket, "404 Not Found", string.Empty);
                    continue;
                }

                Reply(socket, "200 OK", "<html><body><h2>Authorization received.</h2><p>You can close this tab and return to Unity.</p></body></html>");

                if (query.TryGetValue("error", out string consentError))
                {
                    error = $"Google sign-in returned an error: {consentError}.";
                    return null;
                }

                if (!query.TryGetValue("state", out string state) || state != expectedState)
                {
                    error = "Google sign-in redirect carried a mismatched state parameter.";
                    return null;
                }

                if (!query.TryGetValue("code", out string code) || string.IsNullOrEmpty(code))
                {
                    error = "Google sign-in redirect did not include an authorization code.";
                    return null;
                }

                error = null;
                return code;
            }

            error = "Timed out waiting for the Google sign-in redirect.";
            return null;
        }

        // Returns the query of a "GET /?..." request that carries the redirect, or null for anything else.
        private static Dictionary<string, string> ParseRedirect(string request)
        {
            string firstLine = request.Split('\n')[0];
            if (!firstLine.StartsWith("GET /?", StringComparison.Ordinal))
                return null;

            int start = firstLine.IndexOf('?') + 1;
            int end = firstLine.IndexOf(' ', start);
            string queryString = end > start ? firstLine.Substring(start, end - start) : firstLine.Substring(start);
            Dictionary<string, string> query = new Dictionary<string, string>();
            foreach (string pair in queryString.Split('&'))
            {
                int eq = pair.IndexOf('=');
                if (eq > 0)
                    query[Uri.UnescapeDataString(pair.Substring(0, eq))] = Uri.UnescapeDataString(pair.Substring(eq + 1));
            }

            return query.ContainsKey("code") || query.ContainsKey("error") || query.ContainsKey("state") ? query : null;
        }

        private static void Reply(Socket socket, string status, string html)
        {
            string response = $"HTTP/1.1 {status}\r\nContent-Type: text/html; charset=utf-8\r\nConnection: close\r\n\r\n{html}";
            try
            {
                socket.Send(Encoding.UTF8.GetBytes(response));
            }
            catch (SocketException)
            {
                // The browser went away; the code, if any, is already read.
            }
        }
    }
}
