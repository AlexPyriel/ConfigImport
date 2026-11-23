using System;
using System.Security.Cryptography;
using System.Text;

namespace GDF.ConfigImport
{
    /// <summary>
    /// PKCE (RFC 7636) for the desktop OAuth flow, which Google requires because a desktop app cannot keep its client
    /// secret: a random verifier stays on this machine, its SHA-256 challenge goes with the consent request.
    /// </summary>
    internal static class Pkce
    {
        private const string UNRESERVED = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-._~";
        private const int VERIFIER_LENGTH = 64;

        internal static string CreateVerifier()
        {
            byte[] random = new byte[VERIFIER_LENGTH];
            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
                generator.GetBytes(random);

            StringBuilder verifier = new StringBuilder(VERIFIER_LENGTH);
            foreach (byte value in random)
                verifier.Append(UNRESERVED[value % UNRESERVED.Length]);

            return verifier.ToString();
        }

        internal static string Challenge(string verifier)
        {
            using SHA256 sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Encoding.ASCII.GetBytes(verifier));
            return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        }
    }
}
