using UnityEditor;

namespace GDF.ConfigImport
{
    /// <summary>Refresh tokens in this machine's <see cref="EditorPrefs"/>, keyed by OAuth client id.</summary>
    internal sealed class EditorPrefsTokenStore : ITokenStore
    {
        private const string PREFIX = "GDF.ConfigImport.OAuth.";

        public string GetRefreshToken(string clientId) => EditorPrefs.GetString(Key(clientId), string.Empty);

        public void SetRefreshToken(string clientId, string token) => EditorPrefs.SetString(Key(clientId), token);

        public void DeleteRefreshToken(string clientId) => EditorPrefs.DeleteKey(Key(clientId));

        private static string Key(string clientId) => PREFIX + (clientId ?? "unassigned") + ".refresh_token";
    }
}
