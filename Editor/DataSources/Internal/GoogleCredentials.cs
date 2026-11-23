using System;
using UnityEditor;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Where the Google secrets live: never in an asset. An environment variable wins (for CI); otherwise the value
    /// is kept in this machine's <see cref="EditorPrefs"/>, entered through the data source inspector.
    /// </summary>
    internal static class GoogleCredentials
    {
        internal const string API_KEY_ENVIRONMENT_VARIABLE = "GDF_GOOGLE_SHEETS_API_KEY";
        internal const string CLIENT_SECRET_ENVIRONMENT_VARIABLE = "GDF_GOOGLE_OAUTH_CLIENT_SECRET";

        private const string API_KEY_PREF = "GDF.ConfigImport.GoogleSheets.ApiKey";
        private const string SECRET_PREF_PREFIX = "GDF.ConfigImport.OAuth.";

        internal static bool ApiKeyFromEnvironment => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(API_KEY_ENVIRONMENT_VARIABLE));

        internal static string ApiKey => FirstNonEmpty(Environment.GetEnvironmentVariable(API_KEY_ENVIRONMENT_VARIABLE), EditorPrefs.GetString(API_KEY_PREF, string.Empty));

        internal static void SetApiKey(string value) => Store(API_KEY_PREF, value);

        internal static bool ClientSecretFromEnvironment => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(CLIENT_SECRET_ENVIRONMENT_VARIABLE));

        internal static string ClientSecret(string clientId) =>
            FirstNonEmpty(Environment.GetEnvironmentVariable(CLIENT_SECRET_ENVIRONMENT_VARIABLE), EditorPrefs.GetString(SecretPref(clientId), string.Empty));

        internal static void SetClientSecret(string clientId, string value) => Store(SecretPref(clientId), value);

        private static string SecretPref(string clientId) => SECRET_PREF_PREFIX + (clientId ?? "unassigned") + ".client_secret";

        private static void Store(string pref, string value)
        {
            if (string.IsNullOrEmpty(value))
                EditorPrefs.DeleteKey(pref);
            else
                EditorPrefs.SetString(pref, value);
        }

        private static string FirstNonEmpty(string first, string second) =>
            !string.IsNullOrEmpty(first) ? first : string.IsNullOrEmpty(second) ? null : second;
    }
}
