using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GDF.ConfigImport.Tests
{
    /// <summary>
    /// Google data sources on scripted HTTP: tab by name through the Sheets API (CI-02, CI-05), the API key and
    /// client secret outside the asset with PKCE (CI-17), and a sign-in that survives being offline (CI-11).
    /// </summary>
    public sealed class GoogleSourcesTests
    {
        private const string VALUES_OK = "{\"range\":\"'Items'!A1:C3\",\"majorDimension\":\"ROWS\",\"values\":[[\"Id\",\"Speed\",\"Boss\"],[\"pike\",0.5,false],[\"troll\",12345678901,true]]}";
        private const string UNKNOWN_TAB = "{\"error\":{\"code\":400,\"message\":\"Unable to parse range: 'Nope'\",\"status\":\"INVALID_ARGUMENT\"}}";

        private readonly List<Object> _created = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in _created)
                Object.DestroyImmediate(obj);
        }

        // CI-05
        [Test]
        public void PublicSource_ReadsRawValuesOfTheNamedTab()
        {
            FakeHttp http = new();
            http.Reply(200, VALUES_OK);
            GoogleSheetsDataSource source = Public(http);

            Assert.That(source.TryFetch("Items", ECellValues.Raw, out List<List<string>> rows, out string error), Is.True, error);

            Assert.That(rows[1], Is.EqualTo(new[] { "pike", "0.5", "false" }));
            Assert.That(rows[2][1], Is.EqualTo("12345678901"));
            Assert.That(http.Requests[0].Url, Does.Contain("valueRenderOption=UNFORMATTED_VALUE"));
            Assert.That(http.Requests[0].Url, Does.Contain("values/%27Items%27"));
            Assert.That(http.Requests[0].Url, Does.Contain("key=test-key"));
        }

        [Test]
        public void PublicSource_AsksForFormattedTextWhenRequested()
        {
            FakeHttp http = new();
            http.Reply(200, VALUES_OK);

            Public(http).TryFetch("Items", ECellValues.Formatted, out _, out _);

            Assert.That(http.Requests[0].Url, Does.Contain("valueRenderOption=FORMATTED_VALUE"));
        }

        // CI-02
        [Test]
        public void UnknownTab_IsAnError()
        {
            FakeHttp http = new();
            http.Reply(400, UNKNOWN_TAB);

            Assert.That(Public(http).TryFetch("Nope", ECellValues.Raw, out _, out string error), Is.False);
            Assert.That(error, Does.Contain("does not exist"));
        }

        // CI-02
        [Test]
        public void ReplyForAnotherTab_IsAnError()
        {
            FakeHttp http = new();
            http.Reply(200, VALUES_OK);

            Assert.That(Public(http).TryFetch("Prices", ECellValues.Raw, out _, out _), Is.False);
        }

        [Test]
        public void TabNameWithQuote_IsQuotedForTheApi()
        {
            Assert.That(SheetsApi.QuoteSheet("Bob's items"), Is.EqualTo("'Bob''s items'"));
        }

        // CI-17
        [Test]
        public void PublicSource_WithoutApiKey_FailsWithoutCallingGoogle()
        {
            FakeHttp http = new();
            GoogleSheetsDataSource source = Public(http);
            source.ApiKeyProvider = () => null;

            Assert.That(source.TryFetch("Items", ECellValues.Raw, out _, out string error), Is.False);
            Assert.That(error, Does.Contain(GoogleCredentials.API_KEY_ENVIRONMENT_VARIABLE));
            Assert.That(http.Requests, Is.Empty);
        }

        // CI-17
        [Test]
        public void SecretsAreNotSerializedIntoTheAsset()
        {
            Assert.That(new SerializedObject(Track(ScriptableObject.CreateInstance<GoogleSheetsOAuthDataSource>())).FindProperty("_clientSecret"), Is.Null);
            Assert.That(new SerializedObject(Track(ScriptableObject.CreateInstance<GoogleSheetsDataSource>())).FindProperty("_apiKey"), Is.Null);
        }

        // CI-17
        [Test]
        public void PkceChallenge_MatchesTheRfcExample()
        {
            Assert.That(Pkce.Challenge("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk"), Is.EqualTo("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM"));
            Assert.That(Pkce.CreateVerifier(), Has.Length.EqualTo(64));
        }

        // CI-11
        [Test]
        public void OfflineRefresh_KeepsTheSignIn()
        {
            FakeHttp http = new();
            http.Offline();
            FakeTokenStore tokens = new();
            tokens.SetRefreshToken("client", "refresh-1");
            GoogleSheetsOAuthDataSource source = OAuth(http, tokens);

            Assert.That(source.TryFetch("Items", ECellValues.Raw, out _, out string error), Is.False);

            Assert.That(error, Does.Contain("Could not reach Google"));
            Assert.That(tokens.GetRefreshToken("client"), Is.EqualTo("refresh-1"));
        }

        // CI-11
        [Test]
        public void RevokedSignIn_IsDroppedAndBatchModeDoesNotOpenABrowser()
        {
            FakeHttp http = new();
            http.Reply(400, "{\"error\":\"invalid_grant\",\"error_description\":\"Token has been expired or revoked.\"}");
            FakeTokenStore tokens = new();
            tokens.SetRefreshToken("client", "refresh-1");
            GoogleSheetsOAuthDataSource source = OAuth(http, tokens);

            Assert.That(source.TryFetch("Items", ECellValues.Raw, out _, out string error), Is.False);

            Assert.That(tokens.GetRefreshToken("client"), Is.Empty);
            Assert.That(error, Does.Contain("Batch mode"));
            Assert.That(http.Requests, Has.Count.EqualTo(1));
        }

        [Test]
        public void ValidSignIn_ReadsTheTabWithTheAccessToken()
        {
            FakeHttp http = new();
            http.Reply(200, "{\"access_token\":\"access-1\",\"expires_in\":3599}");
            http.Reply(200, VALUES_OK);
            FakeTokenStore tokens = new();
            tokens.SetRefreshToken("client", "refresh-1");
            GoogleSheetsOAuthDataSource source = OAuth(http, tokens);

            Assert.That(source.TryFetch("Items", ECellValues.Raw, out List<List<string>> rows, out string error), Is.True, error);

            Assert.That(rows, Has.Count.EqualTo(3));
            Assert.That(http.Requests[0].Form, Does.Not.Contain("client_secret"), "No secret is sent when none is configured.");
            Assert.That(http.Requests[1].Token, Is.EqualTo("access-1"));
        }

        private GoogleSheetsDataSource Public(FakeHttp http)
        {
            GoogleSheetsDataSource source = Track(ScriptableObject.CreateInstance<GoogleSheetsDataSource>());
            SetString(source, "_spreadsheetId", "sheet-id");
            source.Http = http;
            source.ApiKeyProvider = () => "test-key";
            return source;
        }

        private GoogleSheetsOAuthDataSource OAuth(FakeHttp http, FakeTokenStore tokens)
        {
            GoogleSheetsOAuthDataSource source = Track(ScriptableObject.CreateInstance<GoogleSheetsOAuthDataSource>());
            SetString(source, "_spreadsheetId", "sheet-id");
            SetString(source, "_clientId", "client");
            source.Http = http;
            source.Tokens = tokens;
            source.ClientSecretProvider = _ => null;
            source.IsBatchMode = () => true;
            return source;
        }

        private static void SetString(Object target, string property, string value)
        {
            SerializedObject so = new(target);
            so.FindProperty(property).stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }
    }
}
