using System;
using UnityEditor;

namespace GDF.ConfigImport
{
    /// <summary>
    /// Where the Google Sheets API key lives: never in an asset. An environment variable wins (for CI); otherwise the
    /// value is kept in this machine's <see cref="EditorPrefs"/>, entered through the data source inspector. Messages
    /// that may echo the key show it masked.
    /// </summary>
    internal static class GoogleCredentials
    {
        internal const string API_KEY_ENVIRONMENT_VARIABLE = "GDF_GOOGLE_SHEETS_API_KEY";

        private const string API_KEY_PREF = "GDF.ConfigImport.GoogleSheets.ApiKey";

        internal static bool ApiKeyFromEnvironment => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(API_KEY_ENVIRONMENT_VARIABLE));

        internal static string ApiKey => FirstNonEmpty(Environment.GetEnvironmentVariable(API_KEY_ENVIRONMENT_VARIABLE), EditorPrefs.GetString(API_KEY_PREF, string.Empty));

        internal static void SetApiKey(string value) => Store(API_KEY_PREF, value);

        /// <summary>Shows a key as its first and last four characters, so a log never carries it whole.</summary>
        /// <param name="key">API key.</param>
        /// <returns>The masked key; <c>****</c> for a short or empty key.</returns>
        internal static string Mask(string key)
        {
            return string.IsNullOrEmpty(key) || key.Length <= 8 ? "****" : key.Substring(0, 4) + "…" + key.Substring(key.Length - 4);
        }

        /// <summary>Replaces every occurrence of a key in a message with its masked form.</summary>
        /// <param name="message">Message that may contain the key.</param>
        /// <param name="key">API key.</param>
        /// <returns>The message without the key.</returns>
        internal static string Mask(string message, string key)
        {
            return string.IsNullOrEmpty(message) || string.IsNullOrEmpty(key) ? message : message.Replace(key, Mask(key));
        }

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
