using System.Collections.Generic;

namespace GDF.ConfigImport.Tests
{
    /// <summary>In-memory refresh tokens, so tests never touch the developer's EditorPrefs.</summary>
    internal sealed class FakeTokenStore : ITokenStore
    {
        private readonly Dictionary<string, string> _tokens = new();

        public string GetRefreshToken(string clientId) => _tokens.TryGetValue(clientId, out string token) ? token : string.Empty;

        public void SetRefreshToken(string clientId, string token) => _tokens[clientId] = token;

        public void DeleteRefreshToken(string clientId) => _tokens.Remove(clientId);
    }
}
