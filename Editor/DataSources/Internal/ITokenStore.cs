namespace GDF.ConfigImport
{
    /// <summary>Keeps the OAuth refresh token per client id; tests replace it.</summary>
    internal interface ITokenStore
    {
        string GetRefreshToken(string clientId);

        void SetRefreshToken(string clientId, string token);

        void DeleteRefreshToken(string clientId);
    }
}
