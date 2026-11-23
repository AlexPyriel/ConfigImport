using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Data source for private Google spreadsheets, read through the Google Sheets API after an OAuth 2.0 desktop
    /// sign-in with PKCE and a loopback redirect, as Google recommends for desktop apps.
    /// <para>
    /// The client id lives in the asset. The client secret does not: enter it on the inspector (kept in this
    /// machine's EditorPrefs) or set <c>GDF_GOOGLE_OAUTH_CLIENT_SECRET</c>; it is optional when the client does not
    /// need one. The refresh token is kept in EditorPrefs per client id, so each developer signs in once per machine.
    /// A refresh token is dropped only when Google rejects it (<c>invalid_grant</c>), never because the network is
    /// down. Batch mode never opens a browser: sign in from the editor first.
    /// </para>
    /// </summary>
    [CreateAssetMenu(menuName = "GDF/Config Import/Data Source/Google Sheets (OAuth2)", fileName = "GoogleSheetsOAuthDataSource", order = 2)]
    public sealed class GoogleSheetsOAuthDataSource : ScriptableObject, IDataSource
    {
        private const string OPEN_URL_FORMAT = "https://docs.google.com/spreadsheets/d/{0}";
        private const string AUTH_URL = "https://accounts.google.com/o/oauth2/v2/auth";
        private const string TOKEN_URL = "https://oauth2.googleapis.com/token";
        private const string SCOPE = "https://www.googleapis.com/auth/spreadsheets.readonly";
        private static readonly TimeSpan ConsentTimeout = TimeSpan.FromMinutes(2);

        [SerializeField]
        [Tooltip("Google Spreadsheet ID. Pulled from the URL between /d/ and /edit.")]
        private string _spreadsheetId;

        [SerializeField]
        [Tooltip("OAuth 2.0 Client ID (Desktop app type) from Google Cloud Console. Not a secret.")]
        private string _clientId;

        [SerializeField]
        [Tooltip("Loopback port for the sign-in redirect. 0 picks a free port, as Google recommends.")]
        private int _loopbackPort;

        /// <summary>Spreadsheet id configured in the inspector.</summary>
        public string SpreadsheetId => _spreadsheetId;

        /// <summary>OAuth client id configured in the inspector.</summary>
        public string ClientId => _clientId;

        internal ISheetsHttp Http { get; set; } = new WebRequestSheetsHttp();

        internal ITokenStore Tokens { get; set; } = new EditorPrefsTokenStore();

        internal Func<string, string> ClientSecretProvider { get; set; } = GoogleCredentials.ClientSecret;

        internal Func<bool> IsBatchMode { get; set; } = () => Application.isBatchMode;

        /// <inheritdoc />
        public string Describe()
        {
            return string.IsNullOrEmpty(_spreadsheetId)
                ? "GoogleSheetsOAuthDataSource(<unassigned>)"
                : $"GoogleSheetsOAuthDataSource({_spreadsheetId})";
        }

        /// <inheritdoc />
        public string GetBrowseUrl()
        {
            return string.IsNullOrEmpty(_spreadsheetId) ? null : string.Format(OPEN_URL_FORMAT, _spreadsheetId);
        }

        /// <inheritdoc />
        public bool TryFetch(string sheetName, ECellValues values, out List<List<string>> rows, out string error)
        {
            rows = null;
            if (string.IsNullOrEmpty(_spreadsheetId))
            {
                error = "GoogleSheetsOAuthDataSource has no spreadsheet id assigned.";
                return false;
            }

            if (string.IsNullOrEmpty(_clientId))
            {
                error = "GoogleSheetsOAuthDataSource requires an OAuth client id (Desktop app) from Google Cloud Console.";
                return false;
            }

            if (string.IsNullOrWhiteSpace(sheetName))
            {
                error = "GoogleSheetsOAuthDataSource requires a non-empty sheet name for the entry.";
                return false;
            }

            string accessToken = EnsureAccessToken(out error);
            if (accessToken == null)
                return false;

            string sheet = sheetName.Trim();
            HttpResponse response = Http.Send(SheetsApi.ValuesUrl(_spreadsheetId, sheet, values, null), null, accessToken);
            return SheetsApi.TryReadValues(response, sheet, out rows, out error);
        }

        /// <summary>Forgets this machine's sign-in for the client id; the next fetch asks to sign in again.</summary>
        public void SignOut() => Tokens.DeleteRefreshToken(_clientId);

        private string EnsureAccessToken(out string error)
        {
            string refreshToken = Tokens.GetRefreshToken(_clientId);
            if (!string.IsNullOrEmpty(refreshToken))
            {
                HttpResponse response = Http.Send(TOKEN_URL, Form(
                    ("client_id", _clientId),
                    ("client_secret", ClientSecretProvider(_clientId)),
                    ("refresh_token", refreshToken),
                    ("grant_type", "refresh_token")), null);

                if (TryReadToken(response, "access_token", out string accessToken))
                {
                    error = null;
                    return accessToken;
                }

                if (!IsInvalidGrant(response))
                {
                    // Offline, a timeout or a server hiccup: keep the sign-in and report the problem.
                    error = response.Status == 0
                        ? $"Could not reach Google to refresh the sign-in: {response.TransportError}"
                        : $"Google refused to refresh the sign-in ({response.Status}): {SheetsApi.ErrorMessage(response.Body)}";
                    return null;
                }

                Tokens.DeleteRefreshToken(_clientId);
            }

            if (IsBatchMode())
            {
                error = "No Google sign-in on this machine. Batch mode cannot open a browser: run one import from the editor to sign in.";
                return null;
            }

            return SignIn(out error);
        }

        private string SignIn(out string error)
        {
            TcpListener listener = new TcpListener(IPAddress.Loopback, Mathf.Max(0, _loopbackPort));
            try
            {
                listener.Start();
            }
            catch (SocketException exception)
            {
                error = $"Could not open loopback port {_loopbackPort} for the sign-in redirect: {exception.Message}";
                return null;
            }

            try
            {
                int port = ((IPEndPoint)listener.LocalEndpoint).Port;
                string redirectUri = $"http://127.0.0.1:{port}";
                string state = Guid.NewGuid().ToString("N");
                string verifier = Pkce.CreateVerifier();

                Application.OpenURL(AUTH_URL + "?" + Form(
                    ("client_id", _clientId),
                    ("redirect_uri", redirectUri),
                    ("response_type", "code"),
                    ("scope", SCOPE),
                    ("access_type", "offline"),
                    ("prompt", "consent"),
                    ("state", state),
                    ("code_challenge", Pkce.Challenge(verifier)),
                    ("code_challenge_method", "S256")));

                string code = LoopbackReceiver.WaitForCode(listener, state, ConsentTimeout, ShowWaitingProgress, out error);
                if (code == null)
                    return null;

                HttpResponse response = Http.Send(TOKEN_URL, Form(
                    ("client_id", _clientId),
                    ("client_secret", ClientSecretProvider(_clientId)),
                    ("code", code),
                    ("code_verifier", verifier),
                    ("redirect_uri", redirectUri),
                    ("grant_type", "authorization_code")), null);

                if (TryReadToken(response, "refresh_token", out string refreshToken))
                    Tokens.SetRefreshToken(_clientId, refreshToken);

                if (TryReadToken(response, "access_token", out string accessToken))
                {
                    error = null;
                    return accessToken;
                }

                error = $"Google sign-in failed ({response.Status}): {SheetsApi.ErrorMessage(response.Body ?? response.TransportError)}";
                return null;
            }
            finally
            {
                listener.Stop();
                EditorUtility.ClearProgressBar();
            }
        }

        private static bool ShowWaitingProgress() =>
            EditorUtility.DisplayCancelableProgressBar("Google sign-in", "Finish the sign-in in your browser…", 0.5f);

        private static bool TryReadToken(HttpResponse response, string field, out string token)
        {
            token = null;
            if (response.Status != 200)
                return false;

            try
            {
                token = (string)JObject.Parse(response.Body ?? string.Empty)[field];
            }
            catch (Exception)
            {
                return false;
            }

            return !string.IsNullOrEmpty(token);
        }

        private static bool IsInvalidGrant(HttpResponse response)
        {
            if (response.Status != 400 || string.IsNullOrEmpty(response.Body))
                return false;

            try
            {
                return (string)JObject.Parse(response.Body)["error"] == "invalid_grant";
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string Form(params (string Name, string Value)[] fields)
        {
            List<string> pairs = new List<string>();
            foreach ((string fieldName, string value) in fields)
                if (!string.IsNullOrEmpty(value))
                    pairs.Add(fieldName + "=" + Uri.EscapeDataString(value));

            return string.Join("&", pairs);
        }
    }
}
